using BusinessManagement.Platform.Customization.DTOs;
using BusinessManagement.Platform.Customization.Enums;
using BusinessManagement.Platform.Customization.Persistence;
using BusinessManagement.Platform.Customization.Services;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Xunit;

namespace BusinessManagement.IntegrationTests.Database;

public class CustomizationPlatformIntegrationTests
{
    [Fact]
    public async Task CustomizationPlatform_TenantIsolation_CustomFieldsDoNotLeakAcrossTenants()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var t1Context = new TestTenantContext { TenantId = tenant1 };
        var t2Context = new TestTenantContext { TenantId = tenant2 };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<CustomizationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        // Tenant 1 creates a custom field for SalesOrder
        using (var db1 = new CustomizationDbContext(options, t1Context, userContext))
        {
            var service1 = new CustomFieldService(db1, t1Context);
            var res = await service1.CreateDefinitionAsync(new CreateCustomFieldRequest(
                EntityType: "SalesOrder",
                FieldName: "T1_DeliveryNotes",
                Label: "Delivery Notes",
                FieldType: CustomFieldType.Text,
                SortOrder: 1
            ));
            res.IsSuccess.Should().BeTrue();
        }

        // Tenant 2 creates a custom field with the SAME field name for SalesOrder (valid across tenants!)
        using (var db2 = new CustomizationDbContext(options, t2Context, userContext))
        {
            var service2 = new CustomFieldService(db2, t2Context);
            var res2 = await service2.CreateDefinitionAsync(new CreateCustomFieldRequest(
                EntityType: "SalesOrder",
                FieldName: "T1_DeliveryNotes",
                Label: "T2 Delivery Notes",
                FieldType: CustomFieldType.Text,
                SortOrder: 1
            ));
            res2.IsSuccess.Should().BeTrue();

            var list2 = await service2.GetDefinitionsAsync("SalesOrder");
            list2.IsSuccess.Should().BeTrue();
            list2.Value.Should().HaveCount(1);
            list2.Value![0].Label.Should().Be("T2 Delivery Notes");
        }

        // Verify Tenant 1 only sees their field
        using (var db1 = new CustomizationDbContext(options, t1Context, userContext))
        {
            var service1 = new CustomFieldService(db1, t1Context);
            var list1 = await service1.GetDefinitionsAsync("SalesOrder");
            list1.IsSuccess.Should().BeTrue();
            list1.Value.Should().HaveCount(1);
            list1.Value![0].Label.Should().Be("Delivery Notes");
        }
    }

    [Fact]
    public async Task CustomizationPlatform_TenantIsolation_DocumentTemplatesAndWorkflowRulesIsolated()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant1 = Guid.NewGuid();
        var tenant2 = Guid.NewGuid();

        var t1Context = new TestTenantContext { TenantId = tenant1 };
        var t2Context = new TestTenantContext { TenantId = tenant2 };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<CustomizationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        // Tenant 1 creates custom invoice template and approval rule
        using (var db1 = new CustomizationDbContext(options, t1Context, userContext))
        {
            var templateService1 = new DocumentTemplateService(db1, t1Context);
            var workflowService1 = new WorkflowEngineService(db1, t1Context);

            await templateService1.CreateTemplateAsync(new CreateDocumentTemplateRequest(
                DocumentType: "SalesInvoice",
                TemplateName: "Tenant1 Elegant Template",
                IsDefault: true
            ));

            await workflowService1.CreateRuleAsync(new CreateApprovalRuleRequest(
                EntityType: "SalesInvoice",
                RuleName: "T1 Invoice Approval",
                TriggerCondition: WorkflowTriggerCondition.AmountGreaterThan,
                ThresholdValue: 25000m,
                RequiredApproverRole: "SalesManager"
            ));
        }

        // Tenant 2 queries templates and workflow rules - should see nothing from Tenant 1
        using (var db2 = new CustomizationDbContext(options, t2Context, userContext))
        {
            var templateService2 = new DocumentTemplateService(db2, t2Context);
            var workflowService2 = new WorkflowEngineService(db2, t2Context);

            var templates2 = await templateService2.GetTemplatesAsync("SalesInvoice");
            templates2.Value.Should().BeEmpty();

            var rules2 = await workflowService2.GetRulesAsync("SalesInvoice");
            rules2.Value.Should().BeEmpty();

            // Tenant 2 evaluating a 30,000 transaction should NOT trigger Tenant 1's rule
            var eval2 = await workflowService2.EvaluateTransactionAsync("SalesInvoice", Guid.NewGuid(), 30000m);
            eval2.Value!.RequiresApproval.Should().BeFalse();
        }
    }

    [Fact]
    public async Task CustomizationPlatform_SoftDelete_DefinitionsAreExcludedFromNormalQueries()
    {
        var dbName = Guid.NewGuid().ToString();
        var tenant = Guid.NewGuid();
        var tContext = new TestTenantContext { TenantId = tenant };
        var userContext = new TestCurrentUserContext();

        var options = new DbContextOptionsBuilder<CustomizationDbContext>()
            .UseInMemoryDatabase(dbName)
            .Options;

        Guid defId;
        using (var db = new CustomizationDbContext(options, tContext, userContext))
        {
            var service = new CustomFieldService(db, tContext);
            var createRes = await service.CreateDefinitionAsync(new CreateCustomFieldRequest(
                EntityType: "Customer",
                FieldName: "TaxConsultant",
                Label: "Tax Consultant",
                FieldType: CustomFieldType.Text,
                SortOrder: 1
            ));
            defId = createRes.Value!.Id;
        }

        // Delete definition
        using (var db = new CustomizationDbContext(options, tContext, userContext))
        {
            var service = new CustomFieldService(db, tContext);
            var delRes = await service.DeleteDefinitionAsync(defId);
            delRes.IsSuccess.Should().BeTrue();

            var list = await service.GetDefinitionsAsync("Customer");
            list.Value.Should().BeEmpty();
        }

        // Verify entity still exists in raw db with IsDeleted = true
        using (var db = new CustomizationDbContext(options, tContext, userContext))
        {
            var raw = await db.CustomFieldDefinitions.IgnoreQueryFilters().FirstOrDefaultAsync(f => f.Id == defId);
            raw.Should().NotBeNull();
            raw!.IsDeleted.Should().BeTrue();
            raw.DeletedAt.Should().NotBeNull();
        }
    }
}
