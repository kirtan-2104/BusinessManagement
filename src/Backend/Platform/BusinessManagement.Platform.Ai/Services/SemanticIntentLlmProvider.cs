using System.Text.RegularExpressions;
using BusinessManagement.Platform.Ai.DTOs;
using BusinessManagement.Platform.Ai.Tools;

namespace BusinessManagement.Platform.Ai.Services;

public class SemanticIntentLlmProvider : ILlmProvider
{
    public Task<LlmPlan> DetermineActionAsync(
        string userMessage,
        IEnumerable<IAiTool> availableTools,
        CancellationToken cancellationToken = default)
    {
        var msg = userMessage.Trim().ToLowerInvariant();
        var decisions = new List<LlmToolCallDecision>();
        var toolMap = availableTools.ToDictionary(t => t.Name, StringComparer.OrdinalIgnoreCase);

        // Days parameter extraction (e.g. "last 90 days", "30 days", "year")
        int? extractedDays = null;
        var daysMatch = Regex.Match(msg, @"(\d+)\s*(days|day)");
        if (daysMatch.Success && int.TryParse(daysMatch.Groups[1].Value, out var parsedDays))
        {
            extractedDays = parsedDays;
        }
        else if (msg.Contains("quarter") || msg.Contains("3 months"))
        {
            extractedDays = 90;
        }
        else if (msg.Contains("year") || msg.Contains("annual"))
        {
            extractedDays = 365;
        }
        else if (msg.Contains("week") || msg.Contains("7 days"))
        {
            extractedDays = 7;
        }

        // 1. Inventory & Stock
        if (Regex.IsMatch(msg, @"\b(stock|inventory|godown|warehouse|reorder|quantity|sku|item|shortage|on hand)\b"))
        {
            if (toolMap.ContainsKey("query_stock_inventory"))
            {
                var args = new Dictionary<string, object?>();
                if (msg.Contains("low") || msg.Contains("reorder") || msg.Contains("alert") || msg.Contains("shortage") || msg.Contains("minimum"))
                {
                    args["lowStockOnly"] = true;
                }

                // Look for product keywords (e.g., "stock of X")
                var prodMatch = Regex.Match(msg, @"stock (?:of|for) ([a-zA-Z0-9\-_ ]+)");
                if (prodMatch.Success)
                {
                    args["productSearch"] = prodMatch.Groups[1].Value.Trim();
                }

                decisions.Add(new LlmToolCallDecision("query_stock_inventory", args));
            }
        }

        // 2. Sales & Revenue
        if (Regex.IsMatch(msg, @"\b(sale|sales|revenue|turnover|customer|customers|receivable|receivables|debtor|debtors|invoiced|selling)\b"))
        {
            if (toolMap.ContainsKey("query_sales_performance"))
            {
                var args = new Dictionary<string, object?>();
                if (extractedDays.HasValue) args["days"] = extractedDays.Value;
                if (msg.Contains("unpaid") || msg.Contains("due") || msg.Contains("pending") || msg.Contains("outstanding"))
                {
                    args["unpaidOnly"] = true;
                }
                decisions.Add(new LlmToolCallDecision("query_sales_performance", args));
            }
        }

        // 3. Procurement & Payables
        if (Regex.IsMatch(msg, @"\b(purchase|purchases|procurement|vendor|vendors|supplier|suppliers|payable|payables|creditor|creditors|bill|bills)\b"))
        {
            if (toolMap.ContainsKey("query_procurement_payables"))
            {
                var args = new Dictionary<string, object?>();
                if (extractedDays.HasValue) args["days"] = extractedDays.Value;
                if (msg.Contains("unpaid") || msg.Contains("due") || msg.Contains("pending") || msg.Contains("owe"))
                {
                    args["unpaidOnly"] = true;
                }
                decisions.Add(new LlmToolCallDecision("query_procurement_payables", args));
            }
        }

        // 4. Financials & Profitability
        if (Regex.IsMatch(msg, @"\b(profit|net profit|loss|income|financial|finance|cash|bank|liquid|balance sheet|p&l|ledger|expenses?)\b"))
        {
            if (toolMap.ContainsKey("query_financial_overview"))
            {
                decisions.Add(new LlmToolCallDecision("query_financial_overview", new Dictionary<string, object?>()));
            }
        }

        // 5. Tax & GST
        if (Regex.IsMatch(msg, @"\b(tax|taxes|gst|vat|itc|input tax|output tax|liability|hsn|sac)\b"))
        {
            if (toolMap.ContainsKey("query_tax_compliance"))
            {
                var args = new Dictionary<string, object?>();
                if (extractedDays.HasValue) args["days"] = extractedDays.Value;
                decisions.Add(new LlmToolCallDecision("query_tax_compliance", args));
            }
        }

        // 6. Workflows & Approvals
        if (Regex.IsMatch(msg, @"\b(workflow|approval|approvals|approve|reject|bottleneck|queue)\b"))
        {
            if (toolMap.ContainsKey("query_workflow_approvals"))
            {
                var args = new Dictionary<string, object?>
                {
                    ["status"] = "Pending"
                };
                decisions.Add(new LlmToolCallDecision("query_workflow_approvals", args));
            }
        }

        // If no tool matched, check if it's a general greeting or capability question
        string? immediate = null;
        if (decisions.Count == 0)
        {
            immediate = "Hello! I am your AI Business Assistant. I am connected directly to your enterprise reporting and operations engines with strict tenant isolation and read-only safety.\n\n" +
                        "Here are some questions you can ask me:\n" +
                        "- **Stock & Inventory**: \"Show me low stock items\" or \"What is our inventory on hand?\"\n" +
                        "- **Sales & Revenue**: \"What is our sales performance this month?\" or \"Show top customers\"\n" +
                        "- **Procurement & Payables**: \"How much do we owe suppliers?\" or \"Review recent purchase bills\"\n" +
                        "- **Finance & Cash**: \"What is our net operating profit and cash balance?\"\n" +
                        "- **GST & Compliance**: \"Calculate our net GST tax liability\"\n" +
                        "- **Approvals**: \"Are there any pending approval requests in the workflow queue?\"";
        }

        return Task.FromResult(new LlmPlan(decisions, immediate));
    }

    public Task<string> SynthesizeResponseAsync(
        string userMessage,
        List<(string ToolName, AiToolResult Result)> toolResults,
        CancellationToken cancellationToken = default)
    {
        if (toolResults.Count == 0)
        {
            return Task.FromResult("I processed your query, but no specific application records matched the criteria. Please try broadening your filters or selecting one of the suggested prompts below.");
        }

        var sb = new System.Text.StringBuilder();
        sb.AppendLine("Here is the real-time operational breakdown based on your query:\n");

        foreach (var (toolName, result) in toolResults)
        {
            if (result.Success)
            {
                sb.AppendLine($"• **{FormatToolDisplayName(toolName)}**: {result.Message}");
            }
            else
            {
                sb.AppendLine($"• ⚠️ **{FormatToolDisplayName(toolName)}**: {result.Message}");
            }
        }

        sb.AppendLine("\nYou can inspect the detailed metrics and tabular cards below. Let me know if you would like me to drill into any specific supplier, customer, or transaction ledger.");

        return Task.FromResult(sb.ToString());
    }

    public List<AiSuggestionDto> GenerateSuggestions(string userMessage, List<string> executedTools)
    {
        var suggestions = new List<AiSuggestionDto>();

        if (executedTools.Contains("query_stock_inventory"))
        {
            suggestions.Add(new AiSuggestionDto("Low Stock Replenishment Alerts", "Show me products at or below minimum reorder levels", "Inventory"));
            suggestions.Add(new AiSuggestionDto("Purchase Bills Due", "Show outstanding payables owed to vendors", "Procurement"));
        }
        else if (executedTools.Contains("query_sales_performance"))
        {
            suggestions.Add(new AiSuggestionDto("Unpaid Customer Invoices", "Show all outstanding sales invoices and overdue receivables", "Sales"));
            suggestions.Add(new AiSuggestionDto("Net Operating Profit", "Show financial revenue vs expenses and cash balance", "Finance"));
        }
        else if (executedTools.Contains("query_financial_overview") || executedTools.Contains("query_tax_compliance"))
        {
            suggestions.Add(new AiSuggestionDto("Net GST Liability", "What is our output tax vs input tax credit (ITC) this month?", "Tax"));
            suggestions.Add(new AiSuggestionDto("Pending Approvals", "Show pending document approval requests", "Workflow"));
        }
        else
        {
            suggestions.Add(new AiSuggestionDto("Executive Overview", "Show sales performance and revenue this month", "Sales"));
            suggestions.Add(new AiSuggestionDto("Stock Health", "What is our current stock inventory level?", "Inventory"));
            suggestions.Add(new AiSuggestionDto("GST Tax Position", "Calculate our current GST tax liability and ITC credits", "Tax"));
            suggestions.Add(new AiSuggestionDto("Pending Workflow Queue", "Check pending approval requests", "Workflow"));
        }

        return suggestions;
    }

    private static string FormatToolDisplayName(string toolName) => toolName switch
    {
        "query_stock_inventory" => "Inventory & Stock Engine",
        "query_sales_performance" => "Sales & Customer Receivables",
        "query_procurement_payables" => "Procurement & Vendor Liabilities",
        "query_financial_overview" => "General Ledger & Profitability",
        "query_tax_compliance" => "GST & Tax Compliance",
        "query_workflow_approvals" => "Governance & Approval Workflows",
        _ => toolName
    };
}
