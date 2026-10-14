import { Component, OnInit, inject, signal, ElementRef, ViewChild, AfterViewChecked } from '@angular/core';
import { CommonModule } from '@angular/common';
import { FormsModule } from '@angular/forms';
import {
  AiAssistantService,
  AiChatMessage,
  AiChatResponse,
  AiToolMetadataDto,
  AiSuggestionDto,
  AiDataCardDto,
  AuditLogDto
} from '../../core/services/ai-assistant.service';
import { ToastService } from '../../core/services/toast.service';

interface DisplayMessage {
  id: string;
  role: 'user' | 'assistant';
  content: string;
  timestamp: Date;
  toolCalls?: { name: string; success: boolean; duration: number }[];
  dataCards?: AiDataCardDto[];
}

@Component({
  selector: 'app-ai-assistant',
  standalone: true,
  imports: [CommonModule, FormsModule],
  template: `
    <div class="ai-container">
      <!-- HEADER -->
      <div class="page-header">
        <div>
          <div class="header-title-row">
            <span class="ai-avatar-badge">🤖</span>
            <h1 class="page-title">AI Business Assistant</h1>
            <span class="tag-status">Online • Read-Only</span>
          </div>
          <p class="page-subtitle">Real-time enterprise intelligence querying stock balances, revenue, vendor payables, profit, and GST liabilities.</p>
        </div>
        <div class="header-actions">
          <button class="btn btn-outline" (click)="toggleToolsDrawer()">
            <span>🛠️ {{ showTools() ? 'Hide Tools' : 'Authorized Tools (' + tools().length + ')' }}</span>
          </button>
          <button class="btn btn-outline" (click)="clearChat()">
            <span>🗑️ Clear History</span>
          </button>
        </div>
      </div>

      <!-- RULE 20 GOVERNANCE BANNER -->
      <div class="governance-banner glass-panel">
        <span class="gov-icon">🛡️</span>
        <div class="gov-text">
          <strong>Rule 20 Enterprise Governance Enforced:</strong>
          <span>Zero Raw SQL • Strictly Read-Only • Ambient Tenant Isolation • 100% Audited Tool Invocations</span>
        </div>
      </div>

      <!-- MAIN CONTENT LAYOUT -->
      <div class="chat-layout" [class.drawer-open]="showTools()">
        <!-- CHAT AREA -->
        <div class="chat-main glass-panel">
          <!-- MESSAGES CONTAINER -->
          <div class="messages-viewport" #messagesViewport>
            @if (messages().length === 0) {
              <div class="welcome-card">
                <div class="welcome-avatar">🤖</div>
                <h3>Welcome to your AI Enterprise Co-Pilot</h3>
                <p>Ask natural language business questions and I will query our authorized reporting tools in real-time without modifying any operational records.</p>
                
                <div class="starter-suggestions">
                  <span class="starter-title">Try asking:</span>
                  <div class="starter-chips">
                    @for (s of suggestions(); track s.label) {
                      <button class="starter-chip" (click)="usePrompt(s.prompt)">
                        <span class="chip-cat">{{ s.category }}</span>
                        <span class="chip-label">{{ s.label }}</span>
                      </button>
                    }
                  </div>
                </div>
              </div>
            }

            @for (msg of messages(); track msg.id) {
              <div class="message-row" [class.user-row]="msg.role === 'user'" [class.assistant-row]="msg.role === 'assistant'">
                @if (msg.role === 'assistant') {
                  <div class="avatar-col">
                    <span class="msg-avatar">🤖</span>
                  </div>
                }

                <div class="message-bubble-wrapper">
                  <!-- TOOL EXECUTION BADGES -->
                  @if (msg.toolCalls && msg.toolCalls.length > 0) {
                    <div class="tool-badges-row">
                      @for (t of msg.toolCalls; track t.name) {
                        <span class="tool-badge" [class.tool-fail]="!t.success">
                          {{ t.success ? '⚡' : '⚠️' }} {{ formatToolName(t.name) }} ({{ t.duration }}ms)
                        </span>
                      }
                    </div>
                  }

                  <!-- MESSAGE BUBBLE -->
                  <div class="message-bubble" [class.user-bubble]="msg.role === 'user'" [class.assistant-bubble]="msg.role === 'assistant'">
                    <div class="message-text" [innerHTML]="formatMessageContent(msg.content)"></div>
                    <span class="message-time">{{ msg.timestamp | date:'shortTime' }}</span>
                  </div>

                  <!-- DATA CARDS ATTACHED -->
                  @if (msg.dataCards && msg.dataCards.length > 0) {
                    <div class="data-cards-container">
                      @for (card of msg.dataCards; track card.title) {
                        <div class="ai-card glass-panel">
                          <div class="card-header">
                            <div>
                              <h4 class="card-title">{{ card.title }}</h4>
                              @if (card.subtitle) {
                                <span class="card-subtitle">{{ card.subtitle }}</span>
                              }
                            </div>
                            <span class="card-badge">{{ card.cardType }}</span>
                          </div>

                          <!-- METRICS GRID CARD -->
                          @if (card.cardType === 'MetricsGrid') {
                            <div class="kpi-grid">
                              @for (entry of getCardEntries(card.data); track entry.key) {
                                @if (!isArray(entry.value)) {
                                  <div class="kpi-item">
                                    <span class="kpi-label">{{ formatKey(entry.key) }}</span>
                                    <span class="kpi-value">{{ formatValue(entry.value) }}</span>
                                  </div>
                                }
                              }
                            </div>
                          }

                          <!-- TABLE CARD -->
                          @if (card.cardType === 'Table') {
                            <div class="table-responsive card-table">
                              @if (getTableRows(card.data); as rows) {
                                <table class="data-table">
                                  <thead>
                                    <tr>
                                      @for (col of getTableColumns(rows); track col) {
                                        <th>{{ formatKey(col) }}</th>
                                      }
                                    </tr>
                                  </thead>
                                  <tbody>
                                    @for (row of rows; track $index) {
                                      <tr>
                                        @for (col of getTableColumns(rows); track col) {
                                          <td>{{ formatValue(row[col]) }}</td>
                                        }
                                      </tr>
                                    }
                                  </tbody>
                                </table>
                              }
                            </div>
                          }
                        </div>
                      }
                    </div>
                  }
                </div>

                @if (msg.role === 'user') {
                  <div class="avatar-col">
                    <span class="msg-avatar user-icon">👤</span>
                  </div>
                }
              </div>
            }

            @if (loading()) {
              <div class="message-row assistant-row">
                <div class="avatar-col">
                  <span class="msg-avatar">🤖</span>
                </div>
                <div class="message-bubble assistant-bubble typing-bubble">
                  <div class="typing-dots">
                    <span></span><span></span><span></span>
                  </div>
                  <span class="typing-text">Analyzing query & dispatching authorized tools...</span>
                </div>
              </div>
            }
          </div>

          <!-- FOLLOW UP SUGGESTION CHIPS -->
          @if (suggestions().length > 0 && messages().length > 0) {
            <div class="chips-bar">
              <span class="chips-label">Suggestions:</span>
              <div class="chips-list">
                @for (s of suggestions(); track s.label) {
                  <button class="chip-btn" (click)="usePrompt(s.prompt)">
                    <span>💡 {{ s.label }}</span>
                  </button>
                }
              </div>
            </div>
          }

          <!-- INPUT COMPOSER BAR -->
          <div class="composer-bar">
            <input
              type="text"
              class="composer-input"
              [(ngModel)]="userInput"
              (keydown.enter)="sendMessage()"
              placeholder="Ask a question (e.g. 'Show low stock items', 'What is our net profit?', 'Calculate GST liability')..."
              [disabled]="loading()"
            />
            <button class="btn btn-primary btn-send" (click)="sendMessage()" [disabled]="loading() || !userInput.trim()">
              <span>Send ➔</span>
            </button>
          </div>
        </div>

        <!-- RIGHT DRAWER: AUTHORIZED TOOLS CATALOG -->
        @if (showTools()) {
          <div class="tools-drawer glass-panel">
            <div class="drawer-header">
              <h3>Authorized Tools</h3>
              <button class="btn-close" (click)="showTools.set(false)">&times;</button>
            </div>
            <p class="drawer-sub">The assistant can only query operations via these 6 pre-authorized tools.</p>

            <div class="tools-list">
              @for (tool of tools(); track tool.name) {
                <div class="tool-item" [class.authorized]="tool.isAuthorized" [class.restricted]="!tool.isAuthorized">
                  <div class="tool-item-header">
                    <span class="tool-name">{{ formatToolName(tool.name) }}</span>
                    <span class="perm-status" [class.status-granted]="tool.isAuthorized">
                      {{ tool.isAuthorized ? '✓ Authorized' : '🔒 Restricted' }}
                    </span>
                  </div>
                  <p class="tool-desc">{{ tool.description }}</p>
                  <div class="tool-meta">
                    <span class="perm-req">Requires: <code>{{ tool.requiredPermission ?? 'None' }}</code></span>
                  </div>
                </div>
              }
            </div>
          </div>
        }
      </div>
    </div>
  `,
  styles: [`
    .ai-container {
      display: flex;
      flex-direction: column;
      gap: 16px;
      height: calc(100vh - 100px);
    }

    .page-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      flex-wrap: wrap;
      gap: 12px;
    }

    .header-title-row {
      display: flex;
      align-items: center;
      gap: 12px;
    }

    .ai-avatar-badge {
      font-size: 1.8rem;
    }

    .page-title {
      font-size: 1.6rem;
      font-weight: 700;
      color: #fff;
      margin: 0;
    }

    .page-subtitle {
      color: var(--text-muted, #94a3b8);
      font-size: 0.85rem;
      margin: 4px 0 0 0;
    }

    .tag-status {
      font-size: 0.7rem;
      background: rgba(16, 185, 129, 0.2);
      color: #34d399;
      border: 1px solid rgba(16, 185, 129, 0.4);
      padding: 2px 8px;
      border-radius: 9999px;
      font-weight: 600;
    }

    .governance-banner {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 10px 16px;
      border-radius: 8px;
      background: linear-gradient(90deg, rgba(30, 41, 59, 0.8), rgba(15, 23, 42, 0.9));
      border: 1px solid rgba(59, 130, 246, 0.3);
      font-size: 0.8rem;
      color: #cbd5e1;
    }

    .gov-icon { font-size: 1.2rem; }
    .gov-text strong { color: #60a5fa; margin-right: 6px; }

    /* LAYOUT */
    .chat-layout {
      display: grid;
      grid-template-columns: 1fr;
      gap: 16px;
      flex: 1;
      min-height: 0;
    }

    .chat-layout.drawer-open {
      grid-template-columns: 1fr 340px;
    }

    .chat-main {
      display: flex;
      flex-direction: column;
      border-radius: 12px;
      overflow: hidden;
      border: 1px solid rgba(255, 255, 255, 0.1);
      background: rgba(17, 24, 39, 0.6);
      min-height: 0;
    }

    .messages-viewport {
      flex: 1;
      overflow-y: auto;
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 20px;
    }

    /* WELCOME CARD */
    .welcome-card {
      text-align: center;
      padding: 40px 20px;
      max-width: 600px;
      margin: auto;
    }

    .welcome-avatar { font-size: 3rem; margin-bottom: 12px; }
    .welcome-card h3 { font-size: 1.35rem; color: #fff; margin: 0 0 8px 0; }
    .welcome-card p { color: #94a3b8; font-size: 0.9rem; line-height: 1.5; margin: 0 0 24px 0; }

    .starter-title {
      font-size: 0.8rem;
      text-transform: uppercase;
      letter-spacing: 0.05em;
      color: #94a3b8;
      display: block;
      margin-bottom: 12px;
    }

    .starter-chips {
      display: flex;
      flex-direction: column;
      gap: 8px;
    }

    .starter-chip {
      background: rgba(30, 41, 59, 0.8);
      border: 1px solid rgba(255, 255, 255, 0.1);
      border-radius: 8px;
      padding: 10px 14px;
      display: flex;
      align-items: center;
      gap: 10px;
      color: #e2e8f0;
      cursor: pointer;
      font-size: 0.85rem;
      text-align: left;
      transition: all 0.2s;
    }

    .starter-chip:hover {
      background: rgba(59, 130, 246, 0.2);
      border-color: rgba(59, 130, 246, 0.4);
    }

    .chip-cat {
      background: rgba(59, 130, 246, 0.2);
      color: #60a5fa;
      font-size: 0.7rem;
      padding: 2px 6px;
      border-radius: 4px;
      font-weight: 600;
    }

    /* MESSAGE ROWS */
    .message-row {
      display: flex;
      gap: 12px;
      max-width: 88%;
    }

    .user-row {
      align-self: flex-end;
      flex-direction: row;
    }

    .assistant-row {
      align-self: flex-start;
    }

    .avatar-col {
      flex-shrink: 0;
      width: 32px;
      height: 32px;
      border-radius: 50%;
      background: rgba(30, 41, 59, 0.8);
      display: flex;
      align-items: center;
      justify-content: center;
      border: 1px solid rgba(255, 255, 255, 0.1);
    }

    .msg-avatar { font-size: 1.1rem; }

    .message-bubble-wrapper {
      display: flex;
      flex-direction: column;
      gap: 8px;
      max-width: 100%;
    }

    .tool-badges-row {
      display: flex;
      flex-wrap: wrap;
      gap: 6px;
    }

    .tool-badge {
      font-size: 0.7rem;
      padding: 2px 8px;
      border-radius: 4px;
      background: rgba(16, 185, 129, 0.15);
      color: #34d399;
      border: 1px solid rgba(16, 185, 129, 0.3);
      font-family: monospace;
    }

    .tool-badge.tool-fail {
      background: rgba(239, 68, 68, 0.15);
      color: #f87171;
      border-color: rgba(239, 68, 68, 0.3);
    }

    .message-bubble {
      padding: 14px 18px;
      border-radius: 12px;
      font-size: 0.9rem;
      line-height: 1.5;
      position: relative;
    }

    .user-bubble {
      background: #2563eb;
      color: #fff;
      border-bottom-right-radius: 2px;
    }

    .assistant-bubble {
      background: rgba(30, 41, 59, 0.7);
      color: #f1f5f9;
      border: 1px solid rgba(255, 255, 255, 0.1);
      border-bottom-left-radius: 2px;
    }

    .message-text {
      white-space: pre-wrap;
    }

    .message-time {
      display: block;
      font-size: 0.7rem;
      color: rgba(255, 255, 255, 0.5);
      margin-top: 6px;
      text-align: right;
    }

    /* TYPING INDICATOR */
    .typing-bubble {
      display: flex;
      align-items: center;
      gap: 12px;
      padding: 12px 16px;
    }

    .typing-dots {
      display: flex;
      gap: 4px;
    }

    .typing-dots span {
      width: 6px;
      height: 6px;
      background: #3b82f6;
      border-radius: 50%;
      animation: pulse 1s infinite alternate;
    }

    .typing-dots span:nth-child(2) { animation-delay: 0.2s; }
    .typing-dots span:nth-child(3) { animation-delay: 0.4s; }

    @keyframes pulse {
      0% { opacity: 0.2; transform: scale(0.8); }
      100% { opacity: 1; transform: scale(1.2); }
    }

    .typing-text { font-size: 0.8rem; color: #94a3b8; }

    /* DATA CARDS */
    .data-cards-container {
      display: flex;
      flex-direction: column;
      gap: 12px;
      margin-top: 4px;
    }

    .ai-card {
      border: 1px solid rgba(255, 255, 255, 0.1);
      border-radius: 10px;
      background: rgba(15, 23, 42, 0.7);
      padding: 16px;
    }

    .card-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
      margin-bottom: 12px;
    }

    .card-title {
      margin: 0;
      font-size: 0.95rem;
      font-weight: 700;
      color: #fff;
    }

    .card-subtitle {
      font-size: 0.75rem;
      color: #94a3b8;
    }

    .card-badge {
      font-size: 0.65rem;
      padding: 2px 6px;
      border-radius: 4px;
      background: rgba(59, 130, 246, 0.2);
      color: #60a5fa;
      font-family: monospace;
    }

    .kpi-grid {
      display: grid;
      grid-template-columns: repeat(auto-fit, minmax(140px, 1fr));
      gap: 10px;
    }

    .kpi-item {
      background: rgba(30, 41, 59, 0.5);
      border: 1px solid rgba(255, 255, 255, 0.05);
      border-radius: 8px;
      padding: 10px;
      display: flex;
      flex-direction: column;
      gap: 4px;
    }

    .kpi-label {
      font-size: 0.75rem;
      color: #94a3b8;
    }

    .kpi-value {
      font-size: 1.05rem;
      font-weight: 700;
      color: #fff;
      font-family: monospace;
    }

    .card-table {
      max-height: 220px;
      overflow-y: auto;
    }

    .data-table {
      width: 100%;
      border-collapse: collapse;
      font-size: 0.8rem;
    }

    .data-table th, .data-table td {
      padding: 8px 10px;
      text-align: left;
      border-bottom: 1px solid rgba(255, 255, 255, 0.05);
    }

    .data-table th {
      color: #94a3b8;
      font-size: 0.7rem;
      text-transform: uppercase;
    }

    /* CHIPS BAR */
    .chips-bar {
      display: flex;
      align-items: center;
      gap: 8px;
      padding: 10px 16px;
      border-top: 1px solid rgba(255, 255, 255, 0.05);
      background: rgba(15, 23, 42, 0.4);
      overflow-x: auto;
    }

    .chips-label {
      font-size: 0.75rem;
      color: #94a3b8;
      font-weight: 600;
      flex-shrink: 0;
    }

    .chips-list {
      display: flex;
      gap: 8px;
    }

    .chip-btn {
      background: rgba(30, 41, 59, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.1);
      border-radius: 9999px;
      padding: 4px 12px;
      color: #cbd5e1;
      font-size: 0.75rem;
      cursor: pointer;
      white-space: nowrap;
      transition: all 0.2s;
    }

    .chip-btn:hover {
      background: rgba(59, 130, 246, 0.2);
      border-color: rgba(59, 130, 246, 0.4);
      color: #fff;
    }

    /* COMPOSER */
    .composer-bar {
      display: flex;
      gap: 8px;
      padding: 16px;
      border-top: 1px solid rgba(255, 255, 255, 0.08);
      background: rgba(15, 23, 42, 0.8);
    }

    .composer-input {
      flex: 1;
      background: rgba(30, 41, 59, 0.6);
      border: 1px solid rgba(255, 255, 255, 0.1);
      border-radius: 8px;
      padding: 12px 16px;
      color: #fff;
      font-size: 0.9rem;
      outline: none;
    }

    .composer-input:focus {
      border-color: var(--primary, #3b82f6);
    }

    .btn-send {
      padding: 0 20px;
    }

    /* TOOLS DRAWER */
    .tools-drawer {
      border-radius: 12px;
      border: 1px solid rgba(255, 255, 255, 0.1);
      padding: 20px;
      display: flex;
      flex-direction: column;
      gap: 16px;
      background: rgba(17, 24, 39, 0.8);
      overflow-y: auto;
    }

    .drawer-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .drawer-header h3 { margin: 0; color: #fff; font-size: 1.15rem; }
    .drawer-sub { color: #94a3b8; font-size: 0.8rem; margin: 0; }

    .tools-list {
      display: flex;
      flex-direction: column;
      gap: 12px;
    }

    .tool-item {
      background: rgba(30, 41, 59, 0.5);
      border: 1px solid rgba(255, 255, 255, 0.08);
      border-radius: 8px;
      padding: 12px;
      display: flex;
      flex-direction: column;
      gap: 6px;
    }

    .tool-item.restricted {
      opacity: 0.6;
      border-color: rgba(239, 68, 68, 0.2);
    }

    .tool-item-header {
      display: flex;
      justify-content: space-between;
      align-items: center;
    }

    .tool-name {
      font-weight: 600;
      color: #f1f5f9;
      font-size: 0.85rem;
    }

    .perm-status {
      font-size: 0.7rem;
      font-weight: 600;
      color: #f87171;
    }

    .perm-status.status-granted {
      color: #34d399;
    }

    .tool-desc {
      color: #94a3b8;
      font-size: 0.8rem;
      margin: 0;
      line-height: 1.4;
    }

    .tool-meta {
      font-size: 0.75rem;
      color: #64748b;
    }

    .perm-req code {
      background: rgba(0, 0, 0, 0.3);
      padding: 2px 6px;
      border-radius: 4px;
      color: #60a5fa;
    }

    .btn-close {
      background: transparent;
      border: none;
      color: #94a3b8;
      font-size: 1.4rem;
      cursor: pointer;
    }
  `]
})
export class AiAssistantComponent implements OnInit, AfterViewChecked {
  @ViewChild('messagesViewport') private messagesViewport!: ElementRef;

  private readonly aiService = inject(AiAssistantService);
  private readonly toast = inject(ToastService);

  readonly messages = signal<DisplayMessage[]>([]);
  readonly tools = signal<AiToolMetadataDto[]>([]);
  readonly suggestions = signal<AiSuggestionDto[]>([]);
  readonly loading = signal<boolean>(false);
  readonly showTools = signal<boolean>(false);

  userInput: string = '';
  private shouldScrollBottom = false;

  ngOnInit(): void {
    this.loadTools();
    this.loadSuggestions();
  }

  ngAfterViewChecked(): void {
    if (this.shouldScrollBottom) {
      this.scrollToBottom();
      this.shouldScrollBottom = false;
    }
  }

  private scrollToBottom(): void {
    try {
      if (this.messagesViewport) {
        this.messagesViewport.nativeElement.scrollTop = this.messagesViewport.nativeElement.scrollHeight;
      }
    } catch { }
  }

  loadTools(): void {
    this.aiService.getTools().subscribe({
      next: (res) => {
        if (res.success) this.tools.set(res.data);
      }
    });
  }

  loadSuggestions(): void {
    this.aiService.getSuggestions().subscribe({
      next: (res) => {
        if (res.success) this.suggestions.set(res.data);
      }
    });
  }

  toggleToolsDrawer(): void {
    this.showTools.update(v => !v);
  }

  clearChat(): void {
    this.messages.set([]);
    this.toast.showSuccess('Chat history cleared.');
  }

  usePrompt(prompt: string): void {
    this.userInput = prompt;
    this.sendMessage();
  }

  sendMessage(): void {
    const text = this.userInput.trim();
    if (!text || this.loading()) return;

    const userMsg: DisplayMessage = {
      id: crypto.randomUUID(),
      role: 'user',
      content: text,
      timestamp: new Date()
    };

    this.messages.update(prev => [...prev, userMsg]);
    this.userInput = '';
    this.loading.set(true);
    this.shouldScrollBottom = true;

    this.aiService.chat({ message: text }).subscribe({
      next: (res) => {
        this.loading.set(false);
        if (res.success) {
          const assistantMsg: DisplayMessage = {
            id: crypto.randomUUID(),
            role: 'assistant',
            content: res.data.message,
            timestamp: new Date(res.data.timestamp),
            toolCalls: res.data.toolExecutions.map(t => ({
              name: t.toolName,
              success: t.success,
              duration: t.executionDurationMs
            })),
            dataCards: res.data.dataCards
          };

          this.messages.update(prev => [...prev, assistantMsg]);
          if (res.data.suggestions && res.data.suggestions.length > 0) {
            this.suggestions.set(res.data.suggestions);
          }
        } else {
          this.toast.showError(res.errors?.[0]?.message || 'Query processing failed.');
        }
        this.shouldScrollBottom = true;
      },
      error: (err) => {
        this.loading.set(false);
        this.toast.showError(err.error?.errors?.[0]?.message || 'Failed to communicate with AI Assistant.');
      }
    });
  }

  formatToolName(toolName: string): string {
    return toolName
      .replace(/^query_/, '')
      .split('_')
      .map(w => w.charAt(0).toUpperCase() + w.slice(1))
      .join(' ');
  }

  formatMessageContent(content: string): string {
    if (!content) return '';
    // Format bold markdown (**text** -> <strong>text</strong>)
    return content.replace(/\*\*(.*?)\*\*/g, '<strong>$1</strong>');
  }

  getCardEntries(data: any): { key: string; value: any }[] {
    if (!data || typeof data !== 'object') return [];
    return Object.entries(data).map(([key, value]) => ({ key, value }));
  }

  getTableRows(data: any): any[] | null {
    if (!data) return null;
    if (Array.isArray(data)) return data;
    if (data.items && Array.isArray(data.items)) return data.items;
    if (data.requests && Array.isArray(data.requests)) return data.requests;
    return null;
  }

  getTableColumns(rows: any[]): string[] {
    if (!rows || rows.length === 0) return [];
    return Object.keys(rows[0]).slice(0, 5);
  }

  formatKey(key: string): string {
    return key
      .replace(/([A-Z])/g, ' $1')
      .replace(/^./, str => str.toUpperCase())
      .trim();
  }

  formatValue(value: any): string {
    if (value === null || value === undefined) return '—';
    if (typeof value === 'number') {
      return value.toLocaleString();
    }
    return String(value);
  }

  isArray(val: any): boolean {
    return Array.isArray(val);
  }
}
