import { Injectable, signal } from '@angular/core';

export type ToastType = 'success' | 'error' | 'warning' | 'info';

export interface Toast {
  id: string;
  type: ToastType;
  title?: string;
  message: string;
  duration?: number;
}

@Injectable({
  providedIn: 'root'
})
export class ToastService {
  private readonly _toasts = signal<Toast[]>([]);
  readonly toasts = this._toasts.asReadonly();

  show(toast: Omit<Toast, 'id'>): string {
    const id = 'toast_' + Math.random().toString(36).substring(2, 9);
    const duration = toast.duration ?? 4500;
    const newToast: Toast = { ...toast, id, duration };

    this._toasts.update(current => [...current, newToast]);

    if (duration > 0) {
      setTimeout(() => {
        this.remove(id);
      }, duration);
    }

    return id;
  }

  showSuccess(message: string, title: string = 'Success', duration?: number): string {
    return this.show({ type: 'success', title, message, duration });
  }

  showError(message: string, title: string = 'Error', duration?: number): string {
    return this.show({ type: 'error', title, message, duration: duration ?? 6000 });
  }

  showWarning(message: string, title: string = 'Warning', duration?: number): string {
    return this.show({ type: 'warning', title, message, duration });
  }

  showInfo(message: string, title: string = 'Information', duration?: number): string {
    return this.show({ type: 'info', title, message, duration });
  }

  success(message: string, title: string = 'Success', duration?: number): string {
    return this.showSuccess(message, title, duration);
  }

  error(message: string, title: string = 'Error', duration?: number): string {
    return this.showError(message, title, duration);
  }

  warning(message: string, title: string = 'Warning', duration?: number): string {
    return this.showWarning(message, title, duration);
  }

  info(message: string, title: string = 'Information', duration?: number): string {
    return this.showInfo(message, title, duration);
  }

  remove(id: string): void {
    this._toasts.update(current => current.filter(t => t.id !== id));
  }

  clear(): void {
    this._toasts.set([]);
  }
}
