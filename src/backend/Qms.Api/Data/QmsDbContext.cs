
using Microsoft.EntityFrameworkCore;
using Qms.Api.Models;


namespace Qms.Api.Data;

public class QmsDbContext : DbContext
{
    public QmsDbContext(
        DbContextOptions<QmsDbContext> options)
        : base(options)
    {
    }

    public DbSet<DepartmentApprovalMapping> DepartmentApprovalMappings
        => Set<DepartmentApprovalMapping>();

    public DbSet<DepartmentDCRCreator> DepartmentDCRCreators
        => Set<DepartmentDCRCreator>();

    public DbSet<DepartmentApprovalLevel> DepartmentApprovalLevels
        => Set<DepartmentApprovalLevel>();

    public DbSet<DocumentApprovalMatrix> DocumentApprovalMatrices
        => Set<DocumentApprovalMatrix>();

    public DbSet<AppUser> AppUsers => Set<AppUser>();
    public DbSet<MyProfile> MyProfiles => Set<MyProfile>();
    public DbSet<AccountRequest> AccountRequests => Set<AccountRequest>();

    public  DbSet<Document> Documents => Set<Document>();
    public DbSet<DocumentRevision> DocumentRevisions => Set<DocumentRevision>();

    public  DbSet<DocumentType> DocumentTypes => Set<DocumentType>();
    public  DbSet<QMSDepartment> QMSDepartments => Set<QMSDepartment>();
    public DbSet<PasswordResetToken> PasswordResetTokens
    => Set<PasswordResetToken>();

    public DbSet<MachinesList> MachinesLists => Set<MachinesList>();

    public DbSet<Standards> Standards => Set<Standards>();

    public DbSet<TestingOrMeasuringInstruments> TestingOrMeasuringInstruments => Set<TestingOrMeasuringInstruments>();
    
    public DbSet<QualityPerformanceIndex> QualityPerformanceIndex => Set<QualityPerformanceIndex>();
    public DbSet<ML01Entry> ML01Entries => Set<ML01Entry>();
    public DbSet<ML01Revision> ML01Revisions => Set<ML01Revision>();

    public DbSet<DCRRequest> DCRRequests => Set<DCRRequest>();

    public DbSet<WorkFlowInstance> WorkFlowInstances => Set<WorkFlowInstance>();

    public DbSet<WorkflowStage> WorkflowStages => Set<WorkflowStage>();

    public DbSet<WorkflowAction> WorkflowActions => Set<WorkflowAction>();

    public DbSet<IMSPerformanceIndex> IMSPerformanceIndex => Set<IMSPerformanceIndex>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        modelBuilder.Entity<WorkflowAction>(entity =>
{
    entity.HasKey(x => x.Id);

    entity.Property(x => x.Action)
        .IsRequired()
        .HasMaxLength(20);

    entity.Property(x => x.Comments)
        .HasMaxLength(1000);

    entity.HasOne(x => x.WorkflowStage)
        .WithMany()
        .HasForeignKey(x => x.WorkflowStageId)
        .OnDelete(DeleteBehavior.Restrict);

    entity.HasOne(x => x.ActionByUser)
        .WithMany()
        .HasForeignKey(x => x.ActionByUserId)
        .OnDelete(DeleteBehavior.Restrict);
});
        modelBuilder.Entity<WorkFlowInstance>(entity =>
{
    entity.HasKey(x => x.Id);

    // One DCR can have one workflow instance
    entity.HasOne(x => x.DCRRequest)
        .WithOne()
        .HasForeignKey<WorkFlowInstance>(x => x.DCRRequestId)
        .OnDelete(DeleteBehavior.Restrict);

    // Workflow uses a particular approval configuration
    entity.HasOne(x => x.DepartmentApprovalMapping)
        .WithMany()
        .HasForeignKey(x => x.DepartmentApprovalMappingId)
        .OnDelete(DeleteBehavior.Restrict);
});
        modelBuilder.Entity<WorkflowStage>(entity =>
{
    entity.HasKey(x => x.Id);

    // One WorkflowInstance has many WorkflowStages
    entity.HasOne(x => x.WorkFlowInstance)
        .WithMany()
        .HasForeignKey(x => x.WorkflowInstanceId)
        .OnDelete(DeleteBehavior.Restrict);

    // Stage references its original approval configuration
    entity.HasOne(x => x.DepartmentApprovalLevel)
        .WithMany()
        .HasForeignKey(x => x.DepartmentApprovalLevelId)
        .OnDelete(DeleteBehavior.Restrict);

    // Assigned approver
    entity.HasOne(x => x.Approver)
        .WithMany()
        .HasForeignKey(x => x.ApproverId)
        .OnDelete(DeleteBehavior.Restrict);

    // Prevent duplicate stage numbers in one workflow
    entity.HasIndex(x => new { x.WorkflowInstanceId, x.StageOrder })
        .IsUnique();
});

        modelBuilder.Entity<DCRRequest>(entity =>
 {
     entity.HasKey(x => x.Id);

     entity.Property(x => x.ReferenceNumber)
         .IsRequired()
         .HasMaxLength(50);

     entity.HasIndex(x => x.ReferenceNumber)
         .IsUnique();

     // Department
     entity.HasOne(x => x.Department)
         .WithMany()
         .HasForeignKey(x => x.DepartmentId)
         .OnDelete(DeleteBehavior.Restrict);

     // Document Type
     entity.HasOne(x => x.DocumentType)
         .WithMany()
         .HasForeignKey(x => x.DocumentTypeId)
         .OnDelete(DeleteBehavior.Restrict);

     // Existing Document (optional for Addition)
     entity.HasOne(x => x.Document)
         .WithMany()
         .HasForeignKey(x => x.DocumentId)
         .OnDelete(DeleteBehavior.Restrict);

     // Process Owner
     entity.HasOne(x => x.ProcessOwner)
         .WithMany()
         .HasForeignKey(x => x.ProcessOwnerId)
         .OnDelete(DeleteBehavior.Restrict);

     // Employee who created the DCR
     entity.HasOne(x => x.CreatedByUser)
         .WithMany()
         .HasForeignKey(x => x.CreatedByUserId)
         .OnDelete(DeleteBehavior.Restrict);

    

     entity.Property(x => x.Standard)
.IsRequired()
.HasMaxLength(100);

     entity.Property(x => x.RequestType)
        .IsRequired()
        .HasMaxLength(30);

     entity.Property(x => x.DocumentTitle)
        .HasMaxLength(250);

     entity.Property(x => x.DocumentNo)
        .HasMaxLength(100);

     entity.Property(x => x.DescriptionBeforechange)
        .HasMaxLength(2000);

     entity.Property(x => x.DescriptionAfterchange)
        .HasMaxLength(2000);

     entity.Property(x => x.Reasonforchange)
        .HasMaxLength(2000);

     entity.Property(x => x.AttachmentPath)
        .HasMaxLength(500);

     entity.Property(x => x.Status)
        .IsRequired()
        .HasMaxLength(30);

     entity.Property(x => x.RowVersion)
        .IsRowVersion();
 });

        modelBuilder.Entity<MyProfile>(entity =>
        {
            entity.ToTable("MyProfiles");
            entity.HasKey(profile => profile.Id);

            entity.Property(profile => profile.ProfilePhotoPath)
                .HasMaxLength(255);

            entity.Property(profile => profile.ProfilePhotoContentType)
                .HasMaxLength(100);

            entity.Property(profile => profile.InAppNotifications)
                .IsRequired()
                .HasDefaultValue(true);

            entity.Property(profile => profile.Theme)
                .IsRequired()
                .HasMaxLength(20)
                .HasDefaultValue("System");

            entity.HasOne(profile => profile.User)
                .WithOne(user => user.MyProfile)
                .HasForeignKey<MyProfile>(profile => profile.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<AppUser>(entity =>
        {
            entity.HasKey(u => u.Id);

            entity.Property(u => u.EmployeeId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(u => u.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(u => u.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(u => u.PasswordHash)
                .HasMaxLength(500)
                .IsRequired();

            entity.Property(u => u.Role)
                .HasMaxLength(30)
                .IsRequired();

            entity.Property(u => u.CreatedAtUtc)
                .IsRequired();

            entity.HasIndex(u => u.EmployeeId)
                .IsUnique();

            entity.HasIndex(u => u.Email)
                .IsUnique();

            entity.Property(u => u.TokenVersion)
                .HasDefaultValue(0)
                .IsRequired();

            entity.HasOne(u => u.QMSDepartment)
                .WithMany()
                .HasForeignKey(u => u.DepartmentId)
                .IsRequired(false)
                .OnDelete(DeleteBehavior.Restrict);
        });

        // Department Approval Mapping
        modelBuilder.Entity<DepartmentApprovalMapping>(entity =>
        {
            entity.ToTable("DepartmentApprovalMappings");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.ConfigVersion)
                .IsRequired()
                .HasDefaultValue(1);

            entity.Property(x => x.IsActive)
                .IsRequired()
                .HasDefaultValue(true);

            entity.Property(x => x.CreatedByEmployeeId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(x => x.QMSDepartment)
                .WithMany()
                .HasForeignKey(x => x.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.CreatedByEmployee)
                .WithMany()
                .HasForeignKey(x => x.CreatedByEmployeeId)
                .HasPrincipalKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new { x.DepartmentId, x.ConfigVersion })
                .IsUnique();

            entity.HasIndex(x => x.DepartmentId)
                .IsUnique()
                .HasFilter("[IsActive] = 1");

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_DepartmentApprovalMappings_ConfigVersion",
                    "[ConfigVersion] >= 1");
            });
        });

        // Department DCR Creators
        modelBuilder.Entity<DepartmentDCRCreator>(entity =>
        {
            entity.ToTable("DepartmentDCRCreators");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.CreatorEmployeeId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(x => x.DepartmentApprovalMapping)
                .WithMany(x => x.DCRCreators)
                .HasForeignKey(x => x.DepartmentApprovalMappingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.CreatorEmployee)
                .WithMany()
                .HasForeignKey(x => x.CreatorEmployeeId)
                .HasPrincipalKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.DepartmentApprovalMappingId,
                x.CreatorEmployeeId
            }).IsUnique();
        });

        // Department Approval Levels
        modelBuilder.Entity<DepartmentApprovalLevel>(entity =>
        {
            entity.ToTable("DepartmentApprovalLevels");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.LevelNumber)
                .IsRequired();

            entity.Property(x => x.ApprovalType)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(x => x.ApproverEmployeeId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(x => x.RedirectedApproverEmployeeId)
                .HasMaxLength(50);

            entity.Property(x => x.IsActive)
                .HasDefaultValue(true);

            entity.Property(x => x.CreatedAtUtc)
                .HasDefaultValueSql("SYSUTCDATETIME()");

            entity.HasOne(x => x.DepartmentApprovalMapping)
                .WithMany(x => x.ApprovalLevels)
                .HasForeignKey(x => x.DepartmentApprovalMappingId)
                .OnDelete(DeleteBehavior.Cascade);

            entity.HasOne(x => x.ApproverEmployee)
                .WithMany()
                .HasForeignKey(x => x.ApproverEmployeeId)
                .HasPrincipalKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(x => x.RedirectedApproverEmployee)
                .WithMany()
                .HasForeignKey(x => x.RedirectedApproverEmployeeId)
                .HasPrincipalKey(x => x.EmployeeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(x => new
            {
                x.DepartmentApprovalMappingId,
                x.LevelNumber
            }).IsUnique();

            entity.ToTable(t =>
            {
                t.HasCheckConstraint(
                    "CK_DepartmentApprovalLevels_LevelNumber",
                    "[LevelNumber] >= 1");

                t.HasCheckConstraint(
                    "CK_DepartmentApprovalLevels_ApprovalType",
                    "[ApprovalType] IN ('Department', 'QMSFinal')");
            });
        });
        
        modelBuilder.Entity<QMSDepartment>(entity =>
        {
            entity.ToTable("QMSDepartments");

            entity.HasKey(d => d.DepartmentId);

            entity.Property(d => d.DepartmentCode)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasIndex(d => d.DepartmentCode)
                .IsUnique();

            entity.Property(d => d.DepartmentName)
                .HasMaxLength(100)
                .IsRequired();

            entity.HasIndex(d => d.DepartmentName)
                .IsUnique();

            // Department Head Name
            entity.Property(d => d.DepartmentHeadName)
                .HasMaxLength(150)
                .IsRequired(false);

            entity.Property(d => d.IsActive)
                .HasDefaultValue(true)
                .IsRequired();

            entity.Property(d => d.CreatedAtUtc)
                .HasColumnType("datetime2")
                .HasDefaultValueSql("SYSUTCDATETIME()")
                .IsRequired();

            entity.Property(d => d.UpdatedAtUtc)
                .HasColumnType("datetime2")
                .IsRequired(false);
        });

        modelBuilder.Entity<DocumentType>(entity =>
        {
            entity.HasKey(t => t.DocumentTypeId);

            entity.Property(t => t.TypeCode)
                .HasMaxLength(20)
                .IsRequired();

            entity.Property(t => t.TypeName)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(t => t.IsActive)
                .HasDefaultValue(true)
                .IsRequired();

            entity.HasIndex(t => t.TypeCode)
                .IsUnique();
             entity.Property(x => x.DocumentTypeCode)
        .HasMaxLength(20)
        .IsRequired(false);
        });

        modelBuilder.Entity<Document>(entity =>
        {
            entity.HasKey(d => d.DocumentId);

            entity.Property(d => d.DocumentNo)
                .HasMaxLength(100)
                .IsRequired();

            entity.Property(d => d.Title)
                .HasMaxLength(250)
                .IsRequired();

            entity.HasOne(d => d.QMSDepartment)
                .WithMany(department => department.Documents)
                .HasForeignKey(d => d.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(d => d.DocumentType)
                .WithMany(type => type.Documents)
                .HasForeignKey(d => d.DocumentTypeId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.Property(d => d.RetentionPeriod).HasMaxLength(50)
            .IsRequired(false);

            entity.Property(d => d.Status).HasMaxLength(20).HasDefaultValue("Active")
            .IsRequired();
            entity.Property(d => d.ObseleteDate).HasColumnType("date");

            entity.Property<string>("StandardKey")
                .HasComputedColumnSql(
                    "ISNULL(CONVERT(nvarchar(100), [Standard]), N'')",
                    stored: true)
                .HasMaxLength(100);

            entity.HasIndex(
                "DocumentNo",
                "DocumentTypeId",
                "DepartmentId",
                "StandardKey")
                .IsUnique()
                .HasDatabaseName("UX_Documents_DocumentNo_Type_Department_Standard");
        });

        modelBuilder.Entity<DocumentRevision>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.RevisionNumber)
                .IsRequired();

            entity.Property(r => r.PageCount)
                .IsRequired();

            entity.Property(r => r.RevisionDate)
                .HasColumnType("date")
                .IsRequired();

            entity.HasOne(r => r.Document)
                .WithMany(d => d.Revisions)
                .HasForeignKey(r => r.DocumentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => new
            {
                r.DocumentId,
                r.RevisionNumber
            }).IsUnique();
        });

        modelBuilder.Entity<AccountRequest>(entity =>
        {
            entity.HasKey(r => r.Id);

            entity.Property(r => r.EmployeeId)
                .HasMaxLength(50)
                .IsRequired();

            entity.Property(r => r.FullName)
                .HasMaxLength(150)
                .IsRequired();

            entity.Property(r => r.Email)
                .HasMaxLength(256)
                .IsRequired();

            entity.Property(r => r.Status)
                .HasMaxLength(20)
                .IsRequired();

            entity.HasOne(r => r.QMSDepartment)
                .WithMany()
                .HasForeignKey(r => r.DepartmentId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasOne(r => r.ReviewedByUser)
                .WithMany()
                .HasForeignKey(r => r.ReviewedByUserId)
                .OnDelete(DeleteBehavior.Restrict);

            entity.HasIndex(r => r.Email);

            entity.HasIndex(r => r.EmployeeId);

            entity.HasIndex(r => r.Status);

            entity.Property(r => r.PasswordSetupTokenHash)
                .HasMaxLength(64);

            entity.Property(r => r.PasswordSetupTokenExpiresAtUtc);

            entity.Property(r => r.Role)
                .HasMaxLength(30)
                .HasDefaultValue(QmsRole.User)
                .IsRequired();

            entity.Property(r => r.PasswordHash)
                .HasMaxLength(500);
        });

        modelBuilder.Entity<PasswordResetToken>(entity =>
        {
            entity.HasKey(t => t.Id);

            entity.Property(t => t.TokenHash)
                .HasMaxLength(64)
                .IsRequired();

            entity.Property(t => t.CreatedAtUtc)
                .IsRequired();

            entity.Property(t => t.ExpiresAtUtc)
                .IsRequired();

            entity.HasIndex(t => t.TokenHash)
                .IsUnique();

            entity.HasIndex(t => new
            {
                t.UserId,
                t.ExpiresAtUtc
            });

            entity.HasOne(t => t.User)
                .WithMany()
                .HasForeignKey(t => t.UserId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<MachinesList>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.MachineName)
                .HasMaxLength(150);

            entity.Property(m => m.MachineCategory)
                .HasMaxLength(50);

            entity.Property(m => m.MachineCodeNum)
                .HasMaxLength(50);

            entity.Property(m => m.MachineSlNum)
                .HasMaxLength(50);

            entity.Property(m => m.Make)
                .HasMaxLength(100);

            entity.Property(m => m.CapacityOrSpecification)
                .HasMaxLength(500);

            entity.Property(m => m.CommissionedOn)
                .HasColumnType("date");

            entity.Property(m => m.LoadInHP)
                .HasPrecision(10, 2);

            entity.Property(m => m.Location)
                .HasMaxLength(100);

            entity.HasOne(d => d.DocumentType).WithMany().HasForeignKey(d => d.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<Standards>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.Description)
                .HasMaxLength(250);

            entity.Property(m => m.Pages);

            entity.Property(m => m.Revision);

            entity.Property(m => m.Remarks)
                .HasMaxLength(100);

            entity.HasOne(d => d.DocumentType).WithMany().HasForeignKey(d => d.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<TestingOrMeasuringInstruments>(entity =>
        {
            entity.HasKey(m => m.Id);

            entity.Property(m => m.InstrumentDescription)
                .HasMaxLength(100);

            entity.Property(m => m.InstrumentCodeNum)
                .HasMaxLength(100);

            entity.Property(m => m.InstrumentSlNum)
                .HasMaxLength(50);

            entity.Property(m => m.InstrumentRange)
                .HasMaxLength(75);

            entity.Property(m => m.Make)
                .HasMaxLength(75);

            entity.Property(m => m.Location)
                .HasMaxLength(50);

            entity.Property(m => m.CalibrationFrequency)
                .HasMaxLength(50);

            entity.Property(m => m.Remarks)
                .HasMaxLength(100);

            entity.HasOne(d => d.DocumentType).WithMany().HasForeignKey(d => d.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<QualityPerformanceIndex>(entity =>
        {
            entity.ToTable("QualityPerformanceIndex");

            entity.HasKey(m => m.Id);

            entity.Property(m => m.ProcessOrDept)
                .HasMaxLength(100);

            entity.Property(m => m.MeasurementTitle)
                .HasMaxLength(150);

            entity.Property(m => m.QualityPerformanceIndexFormula)
                .HasMaxLength(500);

            entity.Property(m => m.Targets)
                .HasMaxLength(50);

            entity.Property(m => m.Responsibilities)
                .HasMaxLength(100);

            entity.Property(m => m.DepartmentReview)
                .HasMaxLength(20);

            entity.Property(m => m.QPIReview)
                .HasMaxLength(20);
        });
        modelBuilder.Entity<ML01Entry>(entity =>
        {
            entity.HasKey(x => x.Id);

            entity.Property(x => x.Description).IsRequired().HasMaxLength(200);

            entity.Property(x => x.DocumentNo).IsRequired();

            entity.HasOne(d => d.DocumentType).WithMany().HasForeignKey(d => d.DocumentTypeId).OnDelete(DeleteBehavior.Restrict);

        });

        modelBuilder.Entity<ML01Revision>(entity =>
        {
            entity.HasKey(x => x.Id);
            entity.HasIndex(r => new { r.ML01EntryId, r.RevisionNo });
            entity.Property(x => x.RevisionDate).HasColumnType("date");
            entity.HasOne(r => r.ML01Entry)
       .WithMany(e => e.Revisions)
       .HasForeignKey(r => r.ML01EntryId)
       .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<DocumentApprovalMatrix>(entity =>
        {
            entity.HasKey(e => e.Id);

            // One matrix per Document Type
            entity.HasIndex(e => e.DocumentTypeId)
                .IsUnique();

            // Foreign key relationship
            entity.HasOne(e => e.DocumentType)
                .WithMany()
                .HasForeignKey(e => e.DocumentTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });

        modelBuilder.Entity<IMSPerformanceIndex>(entity =>
        {
            entity.ToTable("IMSPerformanceIndex");

            entity.HasKey(x => x.Id);

            entity.Property(x => x.DepartmentName)
                .IsRequired()
                .HasMaxLength(200);

            entity.Property(x => x.Standard)
                .HasMaxLength(100);

            entity.Property(x => x.MeasurementTitle)
                .IsRequired()
                .HasMaxLength(500);

            entity.Property(x => x.IMSPerformanceIndexFormula);

            entity.Property(x => x.Targets)
                .HasMaxLength(200);

            entity.Property(x => x.Responsibility)
                .HasMaxLength(500);

            entity.Property(x => x.DepartmentReview)
                .HasMaxLength(50);

            entity.Property(x => x.QPIReview)
                .HasMaxLength(50);

            entity.HasOne<DocumentType>()
                .WithMany()
                .HasForeignKey(x => x.DocumentTypeId)
                .OnDelete(DeleteBehavior.Restrict);
        });
    }
}
