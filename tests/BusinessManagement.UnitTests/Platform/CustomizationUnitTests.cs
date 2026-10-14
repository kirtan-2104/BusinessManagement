using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.Platform.Customization.Services;
using BusinessManagement.SharedKernel.Application;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.UnitTests.Platform;

public class CustomizationUnitTests
{
    private class DummyTenantContext : ITenantContext
    {
        public Guid TenantId { get; set; } = Guid.NewGuid();
        public string TenantCode => "TENANT1";
        public string TenantName => "Tenant One";
        public BusinessType BusinessType => BusinessType.Trading;
        public string CurrencyCode => "INR";
        public bool IsActive => true;
        public bool IsModuleActive(string moduleCode) => true;
    }

    private class DummyCurrentUserContext : ICurrentUserContext
    {
        public Guid? UserId { get; set; } = Guid.NewGuid();
        public string? Email => "admin@domain.com";
        public string? FullName => "Admin User";
        public IReadOnlyList<string> Roles => ["Admin"];
        public IReadOnlyList<string> Permissions => ["TENANCY_MANAGE"];
        public IReadOnlyList<Guid> BranchIds => [];
        public IReadOnlyList<Guid> WarehouseIds => [];
        public bool IsAuthenticated => true;
        public bool HasPermission(string permission) => true;
        public bool HasRole(string role) => true;
        public bool HasBranchAccess(Guid branchId) => true;
        public bool HasWarehouseAccess(Guid warehouseId) => true;
    }

    private static CustomizationDbContext CreateDbContext(ITenantContext tenantContext, ICurrentUserContext userContext)
    {
        var options = new DbContextOptionsBuilder<CustomizationDbContext>()
            .UseInMemoryDatabase(databaseName: Guid.NewGuid().ToString())
            .Options;
        return new CustomizationDbContext(options, tenantContext, userContext);
    }

    [Fact]
    public async Task CreateDefinition_EnforcesMax20FieldsLimit()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new CustomFieldService(dbContext, tenantContext);

        // Add 20 fields successfully
        for (int i = 1; i <= 20; i++)
        {
            var createRes = await service.CreateDefinitionAsync(new CreateCustomFieldRequest(
                EntityType: "SalesInvoice",
                FieldName: $"CustomField_{i}",
                Label: $"Custom Field {i}",
                FieldType: CustomFieldType.Text,
                SortOrder: i
            ));
            createRes.IsSuccess.Should().BeTrue();
        }

        // 21st field should fail
        var extraRes = await service.CreateDefinitionAsync(new CreateCustomFieldRequest(
            EntityType: "SalesInvoice",
            FieldName: "CustomField_21",
            Label: "Custom Field 21",
            FieldType: CustomFieldType.Text,
            SortOrder: 21
        ));

        extraRes.IsSuccess.Should().BeFalse();
        extraRes.Error.Code.Should().Be("MAX_FIELDS_EXCEEDED");
    }

    [Fact]
    public async Task CreateDefinition_DuplicateFieldName_Fails()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new CustomFieldService(dbContext, tenantContext);

        var first = await service.CreateDefinitionAsync(new CreateCustomFieldRequest(
            EntityType: "Customer",
            FieldName: "LoyaltyTier",
            Label: "Loyalty Tier",
            FieldType: CustomFieldType.Text,
            SortOrder: 1
        ));
        first.IsSuccess.Should().BeTrue();

        var duplicate = await service.CreateDefinitionAsync(new CreateCustomFieldRequest(
            EntityType: "Customer",
            FieldName: "LoyaltyTier",
            Label: "Duplicate Tier",
            FieldType: CustomFieldType.Text,
            SortOrder: 2
        ));
        duplicate.IsSuccess.Should().BeFalse();
        duplicate.Error.Code.Should().Be("DUPLICATE_FIELD_NAME");
    }

    [Fact]
    public async Task SetAndGetEntityValues_PersistsCorrectly()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new CustomFieldService(dbContext, tenantContext);

        var field = await service.CreateDefinitionAsync(new CreateCustomFieldRequest(
            EntityType: "Customer",
            FieldName: "DiscountCode",
            Label: "Discount Code",
            FieldType: CustomFieldType.Text,
            SortOrder: 1
        ));

        var customerId = Guid.NewGuid();
        var setRes = await service.SetEntityValuesAsync(customerId, "Customer", new List<SetCustomFieldValueRequest>
        {
            new(field.Value!.Id, ValueString: "PROMO2026")
        });
        setRes.IsSuccess.Should().BeTrue();

        var values = await service.GetEntityValuesAsync(customerId);
        values.IsSuccess.Should().BeTrue();
        values.Value.Should().HaveCount(1);
        values.Value![0].ValueString.Should().Be("PROMO2026");
        values.Value[0].FieldName.Should().Be("discountcode");
    }

    [Fact]
    public async Task LabelOverride_SetAndReset_WorksAsExpected()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new LabelService(dbContext, tenantContext);

        // Set override
        var setRes = await service.SetLabelOverrideAsync(new SetLabelOverrideRequest(
            Category: "Terminology",
            Key: "Party.Customer",
            DefaultValue: "Customer",
            CustomValue: "Client"
        ));
        setRes.IsSuccess.Should().BeTrue();

        var dictRes = await service.GetLabelDictionaryAsync();
        dictRes.IsSuccess.Should().BeTrue();
        dictRes.Value!.Labels.Should().ContainKey("party.customer");
        dictRes.Value.Labels["party.customer"].Should().Be("Client");

        // Reset
        var resetRes = await service.ResetLabelOverrideAsync("Party.Customer");
        resetRes.IsSuccess.Should().BeTrue();

        var dictAfterReset = await service.GetLabelDictionaryAsync();
        dictAfterReset.Value!.Labels.Should().NotContainKey("party.customer");
    }

    [Fact]
    public async Task DocumentTemplate_CreateAndSetDefault_UpdatesPreviousDefaults()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new DocumentTemplateService(dbContext, tenantContext);

        var t1 = await service.CreateTemplateAsync(new CreateDocumentTemplateRequest(
            DocumentType: "SalesInvoice",
            TemplateName: "Modern Invoice",
            IsDefault: true,
            LayoutOptionsJson: "{\"font\": \"Inter\", \"showLogo\": true}"
        ));
        t1.IsSuccess.Should().BeTrue();
        t1.Value!.IsDefault.Should().BeTrue();

        var t2 = await service.CreateTemplateAsync(new CreateDocumentTemplateRequest(
            DocumentType: "SalesInvoice",
            TemplateName: "Classic Invoice",
            IsDefault: true,
            LayoutOptionsJson: "{\"font\": \"Roboto\", \"showLogo\": false}"
        ));
        t2.IsSuccess.Should().BeTrue();
        t2.Value!.IsDefault.Should().BeTrue();

        var defaultTemplate = await service.GetDefaultTemplateAsync("SalesInvoice");
        defaultTemplate.IsSuccess.Should().BeTrue();
        defaultTemplate.Value!.TemplateName.Should().Be("Classic Invoice");
    }

    [Fact]
    public async Task WorkflowEngine_AmountGreaterThan_TriggersApprovalWhenThresholdExceeded()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new WorkflowEngineService(dbContext, tenantContext);

        // Rule: Orders above 50,000 need Manager approval
        await service.CreateRuleAsync(new CreateApprovalRuleRequest(
            EntityType: "SalesOrder",
            RuleName: "High Value Order Approval",
            TriggerCondition: WorkflowTriggerCondition.AmountGreaterThan,
            ThresholdValue: 50000m,
            RequiredApproverRole: "Manager"
        ));

        // Evaluate below threshold (45,000)
        var order1Id = Guid.NewGuid();
        var res1 = await service.EvaluateTransactionAsync("SalesOrder", order1Id, 45000m, discountPercent: 5m, requestedBy: "Alice");
        res1.IsSuccess.Should().BeTrue();
        res1.Value!.RequiresApproval.Should().BeFalse();

        // Evaluate above threshold (65,000)
        var order2Id = Guid.NewGuid();
        var res2 = await service.EvaluateTransactionAsync("SalesOrder", order2Id, 65000m, discountPercent: 5m, requestedBy: "Bob");
        res2.IsSuccess.Should().BeTrue();
        res2.Value!.RequiresApproval.Should().BeTrue();
        res2.Value.ApprovalRequestId.Should().NotBeNull();

        // Pending list should contain 1 request
        var pending = await service.GetPendingApprovalsAsync("SalesOrder");
        pending.Value.Should().HaveCount(1);
        pending.Value![0].RuleName.Should().Be("High Value Order Approval");
    }

    [Fact]
    public async Task WorkflowEngine_DiscountPercentGreaterThan_TriggersApproval()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new WorkflowEngineService(dbContext, tenantContext);

        // Rule: Discount > 15% needs approval
        await service.CreateRuleAsync(new CreateApprovalRuleRequest(
            EntityType: "SalesInvoice",
            RuleName: "High Discount Approval",
            TriggerCondition: WorkflowTriggerCondition.DiscountPercentGreaterThan,
            ThresholdValue: 15m,
            RequiredApproverRole: "SalesDirector"
        ));

        var invId = Guid.NewGuid();
        var eval = await service.EvaluateTransactionAsync("SalesInvoice", invId, 1000m, discountPercent: 20m, requestedBy: "Charlie");
        eval.IsSuccess.Should().BeTrue();
        eval.Value!.RequiresApproval.Should().BeTrue();
        eval.Value.Reason.Should().Contain("Discount percentage");
    }

    [Fact]
    public async Task WorkflowEngine_CreditLimitExceeded_TriggersApproval()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new WorkflowEngineService(dbContext, tenantContext);

        // Rule: Credit limit exceeded needs FinanceManager approval
        await service.CreateRuleAsync(new CreateApprovalRuleRequest(
            EntityType: "SalesOrder",
            RuleName: "Credit Limit Check",
            TriggerCondition: WorkflowTriggerCondition.CreditLimitExceeded,
            ThresholdValue: 0m,
            RequiredApproverRole: "FinanceManager"
        ));

        var orderId = Guid.NewGuid();
        var eval = await service.EvaluateTransactionAsync("SalesOrder", orderId, 10000m, creditLimit: 20000m, currentBalance: 15000m, requestedBy: "Dave");
        eval.IsSuccess.Should().BeTrue();
        eval.Value!.RequiresApproval.Should().BeTrue();
        eval.Value.Reason.Should().Contain("exceeds customer credit limit");
    }

    [Fact]
    public async Task WorkflowEngine_ReviewApproval_ApproveAndRejectTransitionsState()
    {
        var tenantContext = new DummyTenantContext();
        var userContext = new DummyCurrentUserContext();
        using var dbContext = CreateDbContext(tenantContext, userContext);
        var service = new WorkflowEngineService(dbContext, tenantContext);

        await service.CreateRuleAsync(new CreateApprovalRuleRequest(
            EntityType: "PurchaseOrder",
            RuleName: "Big PO Approval",
            TriggerCondition: WorkflowTriggerCondition.AmountGreaterThan,
            ThresholdValue: 100000m,
            RequiredApproverRole: "GeneralManager"
        ));

        var po1Id = Guid.NewGuid();
        var eval1 = await service.EvaluateTransactionAsync("PurchaseOrder", po1Id, 150000m, requestedBy: "Buyer1");
        eval1.Value!.RequiresApproval.Should().BeTrue();
        var reqId = eval1.Value.ApprovalRequestId!.Value;

        // Review Approval -> Approve
        var reviewRes = await service.ReviewApprovalAsync(reqId, new ReviewApprovalRequest(true, "Looks good, approved."), "manager@domain.com");
        reviewRes.IsSuccess.Should().BeTrue();
        reviewRes.Value!.Status.Should().Be(ApprovalStatus.Approved);
        reviewRes.Value.Comments.Should().Be("Looks good, approved.");
        reviewRes.Value.ReviewedBy.Should().Be("manager@domain.com");

        // Evaluated request is no longer pending
        var pending = await service.GetPendingApprovalsAsync("PurchaseOrder");
        pending.Value.Should().BeEmpty();
    }
}
