using BusinessManagement.Platform.Customization.Entities;
using BusinessManagement.SharedKernel.Application;
using BusinessManagement.SharedKernel.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace BusinessManagement.Platform.Customization.Persistence;

public class CustomizationDbContext : BaseDbContext
{
    public DbSet<CustomFieldDefinition> CustomFieldDefinitions => Set<CustomFieldDefinition>();
    public DbSet<CustomFieldValue> CustomFieldValues => Set<CustomFieldValue>();
    public DbSet<LabelOverride> LabelOverrides => Set<LabelOverride>();
    public DbSet<DocumentTemplate> DocumentTemplates => Set<DocumentTemplate>();
    public DbSet<ApprovalRule> ApprovalRules => Set<ApprovalRule>();
    public DbSet<ApprovalRequest> ApprovalRequests => Set<ApprovalRequest>();

    public CustomizationDbContext(
        DbContextOptions<CustomizationDbContext> options,
        ITenantContext tenantContext,
        ICurrentUserContext currentUserContext,
        IDomainEventDispatcher? eventDispatcher = null)
        : base(options, tenantContext, currentUserContext, eventDispatcher)
    {
    }

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);

        modelBuilder.HasDefaultSchema("customization");

        // CustomFieldDefinition
        modelBuilder.Entity<CustomFieldDefinition>(b =>
        {
            b.ToTable("CustomFieldDefinitions");
            b.HasKey(c => c.Id);
            b.Property(c => c.EntityType).HasMaxLength(64).IsRequired();
            b.Property(c => c.FieldName).HasMaxLength(64).IsRequired();
            b.Property(c => c.Label).HasMaxLength(128).IsRequired();
            b.Property(c => c.DefaultValue).HasMaxLength(512);

            b.HasIndex(c => new { c.TenantId, c.EntityType, c.FieldName }).IsUnique();
        });

        // CustomFieldValue
        modelBuilder.Entity<CustomFieldValue>(b =>
        {
            b.ToTable("CustomFieldValues");
            b.HasKey(c => c.Id);
            b.Property(c => c.ValueString).HasMaxLength(2000);
            b.Property(c => c.ValueNumber).HasPrecision(18, 4);

            b.HasOne(c => c.Definition)
                .WithMany()
                .HasForeignKey(c => c.CustomFieldDefinitionId)
                .OnDelete(DeleteBehavior.Cascade);

            b.HasIndex(c => new { c.TenantId, c.EntityId, c.CustomFieldDefinitionId }).IsUnique();
        });

        // LabelOverride
        modelBuilder.Entity<LabelOverride>(b =>
        {
            b.ToTable("LabelOverrides");
            b.HasKey(l => l.Id);
            b.Property(l => l.Category).HasMaxLength(64).IsRequired();
            b.Property(l => l.Key).HasMaxLength(128).IsRequired();
            b.Property(l => l.DefaultValue).HasMaxLength(256).IsRequired();
            b.Property(l => l.CustomValue).HasMaxLength(256).IsRequired();

            b.HasIndex(l => new { l.TenantId, l.Key }).IsUnique();
        });

        // DocumentTemplate
        modelBuilder.Entity<DocumentTemplate>(b =>
        {
            b.ToTable("DocumentTemplates");
            b.HasKey(t => t.Id);
            b.Property(t => t.DocumentType).HasMaxLength(64).IsRequired();
            b.Property(t => t.TemplateName).HasMaxLength(128).IsRequired();
            b.Property(t => t.PrimaryColorHex).HasMaxLength(16).IsRequired();
            b.Property(t => t.FontFamily).HasMaxLength(64).IsRequired();

            b.HasIndex(t => new { t.TenantId, t.DocumentType });
        });

        // ApprovalRule
        modelBuilder.Entity<ApprovalRule>(b =>
        {
            b.ToTable("ApprovalRules");
            b.HasKey(r => r.Id);
            b.Property(r => r.EntityType).HasMaxLength(64).IsRequired();
            b.Property(r => r.RuleName).HasMaxLength(128).IsRequired();
            b.Property(r => r.RequiredApproverRole).HasMaxLength(64).IsRequired();
            b.Property(r => r.ThresholdValue).HasPrecision(18, 4);

            b.HasIndex(r => new { r.TenantId, r.EntityType, r.IsActive });
        });

        // ApprovalRequest
        modelBuilder.Entity<ApprovalRequest>(b =>
        {
            b.ToTable("ApprovalRequests");
            b.HasKey(a => a.Id);
            b.Property(a => a.EntityType).HasMaxLength(64).IsRequired();
            b.Property(a => a.RequestedBy).HasMaxLength(128).IsRequired();
            b.Property(a => a.ReviewedBy).HasMaxLength(128);
            b.Property(a => a.Comments).HasMaxLength(1000);
            b.Property(a => a.TriggerValue).HasPrecision(18, 4);

            b.HasOne(a => a.Rule)
                .WithMany()
                .HasForeignKey(a => a.RuleId)
                .OnDelete(DeleteBehavior.Restrict);

            b.HasIndex(a => new { a.TenantId, a.Status, a.EntityType });
            b.HasIndex(a => new { a.TenantId, a.EntityId });
        });
    }
}
