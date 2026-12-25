using System;
using APQPDashboard.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Storage.ValueConversion;

#nullable disable

namespace APQPDashboard.Migrations
{
    [DbContext(typeof(AppDbContext))]
    [Migration("20251108015311_AddMissingTablesAndColumns")]
    partial class AddMissingTablesAndColumns
    {

        protected override void BuildTargetModel(ModelBuilder modelBuilder)
        {
#pragma warning disable 612, 618
            modelBuilder
                .HasAnnotation("ProductVersion", "9.0.10")
                .HasAnnotation("Relational:MaxIdentifierLength", 128);

            SqlServerModelBuilderExtensions.UseIdentityColumns(modelBuilder);

            modelBuilder.Entity("APQPDashboard.Models.APQPProject", b =>
                {
                    b.Property<int>("ProjectId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("ProjectId"));

                    b.Property<int>("CreatedByUserId")
                        .HasColumnType("int");

                    b.Property<int>("CustomerId")
                        .HasColumnType("int");

                    b.Property<string>("Customer_PN")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Description")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("EOL_Status")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("MassPro_Status")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("OSIE_PN")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("OverallStatus")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Phase1_Status")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Phase2_Status")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Phase3_Status")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Remarks")
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("ProjectId");

                    b.HasIndex("CustomerId");

                    b.ToTable("APQPProjects");
                });

            modelBuilder.Entity("APQPDashboard.Models.APQPSection", b =>
                {
                    b.Property<int>("SectionId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("SectionId"));

                    b.Property<DateTime?>("DueDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("PhaseName")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("ProjectId")
                        .HasColumnType("int");

                    b.Property<string>("RejectionComments")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Remarks")
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("SectionName")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("TaskStatus")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("UploadedFilePath")
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("SectionId");

                    b.HasIndex("ProjectId");

                    b.ToTable("APQPSections");
                });

            modelBuilder.Entity("APQPDashboard.Models.ApprovalRequest", b =>
                {
                    b.Property<int>("ApprovalId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("ApprovalId"));

                    b.Property<string>("ApproverComments")
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("ApproverUserId")
                        .HasColumnType("int");

                    b.Property<int>("RequestorUserId")
                        .HasColumnType("int");

                    b.Property<int>("SectionId")
                        .HasColumnType("int");

                    b.Property<string>("Status")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime>("Timestamp")
                        .HasColumnType("datetime2");

                    b.HasKey("ApprovalId");

                    b.HasIndex("ApproverUserId");

                    b.HasIndex("RequestorUserId");

                    b.HasIndex("SectionId");

                    b.ToTable("ApprovalRequests");
                });

            modelBuilder.Entity("APQPDashboard.Models.Customer", b =>
                {
                    b.Property<int>("CustomerId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("CustomerId"));

                    b.Property<string>("CustomerName")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("CustomerId");

                    b.ToTable("Customers");
                });

            modelBuilder.Entity("APQPDashboard.Models.Department", b =>
                {
                    b.Property<int>("DepartmentId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("DepartmentId"));

                    b.Property<string>("DepartmentName")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("DepartmentId");

                    b.ToTable("Departments");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_Assumption", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("AssumptionText")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("ProjectId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("ProjectId");

                    b.ToTable("Phase1_Assumptions");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_BuildSchedule", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime?>("BuildDate")
                        .HasColumnType("datetime2");

                    b.Property<string>("BuildName")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int?>("QtyBuild")
                        .HasColumnType("int");

                    b.Property<int>("VoiceOfCustomerId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("VoiceOfCustomerId");

                    b.ToTable("Phase1_BuildSchedules");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_Conclusion", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("ConclusionText")
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("ProjectId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("ProjectId")
                        .IsUnique();

                    b.ToTable("Phase1_Conclusions");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_ItemRemark", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<bool>("IsDefault")
                        .HasColumnType("bit");

                    b.Property<string>("ItemName")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("ProjectId")
                        .HasColumnType("int");

                    b.Property<string>("Remarks")
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("Id");

                    b.HasIndex("ProjectId");

                    b.ToTable("Phase1_ItemRemarks");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_ShipmentSchedule", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int?>("QtyShipment")
                        .HasColumnType("int");

                    b.Property<string>("Remarks")
                        .HasColumnType("nvarchar(max)");

                    b.Property<DateTime?>("ShipmentDate")
                        .HasColumnType("datetime2");

                    b.Property<int>("VoiceOfCustomerId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("VoiceOfCustomerId");

                    b.ToTable("Phase1_ShipmentSchedules");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_VoiceOfCustomer", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int>("ProjectId")
                        .HasColumnType("int");

                    b.Property<DateTime?>("ProjectKickOffDate")
                        .HasColumnType("datetime2");

                    b.Property<int?>("QtyShipment")
                        .HasColumnType("int");

                    b.Property<int?>("QtyToBuild")
                        .HasColumnType("int");

                    b.Property<DateTime?>("ReleaseOfDocumentsDate")
                        .HasColumnType("datetime2");

                    b.Property<DateTime?>("ShipmentDate")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("ProjectId")
                        .IsUnique();

                    b.ToTable("Phase1_VoiceOfCustomers");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase2_Conclusion", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("ConclusionText")
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("ProjectId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("ProjectId")
                        .IsUnique();

                    b.ToTable("Phase2_Conclusions");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_BuildDetail", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int?>("PPAPBuildQty")
                        .HasColumnType("int");

                    b.Property<int>("ProjectId")
                        .HasColumnType("int");

                    b.Property<int?>("QtyBuild")
                        .HasColumnType("int");

                    b.Property<int?>("QtyShipment")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("ProjectId")
                        .IsUnique();

                    b.ToTable("Phase3_BuildDetails");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_BuildStage", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<DateTime>("BuildDate")
                        .HasColumnType("datetime2");

                    b.Property<int>("BuildDetailId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("BuildDetailId");

                    b.ToTable("Phase3_BuildStages");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_Conclusion", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<string>("ConclusionText")
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("ProjectId")
                        .HasColumnType("int");

                    b.HasKey("Id");

                    b.HasIndex("ProjectId")
                        .IsUnique();

                    b.ToTable("Phase3_Conclusions");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_Shipment", b =>
                {
                    b.Property<int>("Id")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("Id"));

                    b.Property<int>("BuildDetailId")
                        .HasColumnType("int");

                    b.Property<DateTime>("ShipmentDate")
                        .HasColumnType("datetime2");

                    b.HasKey("Id");

                    b.HasIndex("BuildDetailId");

                    b.ToTable("Phase3_Shipments");
                });

            modelBuilder.Entity("APQPDashboard.Models.Role", b =>
                {
                    b.Property<int>("RoleId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("RoleId"));

                    b.Property<string>("RoleName")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.HasKey("RoleId");

                    b.ToTable("Roles");
                });

            modelBuilder.Entity("APQPDashboard.Models.User", b =>
                {
                    b.Property<int>("UserId")
                        .ValueGeneratedOnAdd()
                        .HasColumnType("int");

                    SqlServerPropertyBuilderExtensions.UseIdentityColumn(b.Property<int>("UserId"));

                    b.Property<string>("BadgeNumber")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int?>("DepartmentId")
                        .HasColumnType("int");

                    b.Property<string>("Email")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("Fullname")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<string>("PasswordHash")
                        .IsRequired()
                        .HasColumnType("nvarchar(max)");

                    b.Property<int>("RoleId")
                        .HasColumnType("int");

                    b.HasKey("UserId");

                    b.HasIndex("DepartmentId");

                    b.HasIndex("RoleId");

                    b.ToTable("Users");
                });

            modelBuilder.Entity("APQPDashboard.Models.APQPProject", b =>
                {
                    b.HasOne("APQPDashboard.Models.Customer", "Customer")
                        .WithMany()
                        .HasForeignKey("CustomerId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Customer");
                });

            modelBuilder.Entity("APQPDashboard.Models.APQPSection", b =>
                {
                    b.HasOne("APQPDashboard.Models.APQPProject", "Project")
                        .WithMany()
                        .HasForeignKey("ProjectId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Project");
                });

            modelBuilder.Entity("APQPDashboard.Models.ApprovalRequest", b =>
                {
                    b.HasOne("APQPDashboard.Models.User", "ApproverUser")
                        .WithMany()
                        .HasForeignKey("ApproverUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("APQPDashboard.Models.User", "RequestorUser")
                        .WithMany()
                        .HasForeignKey("RequestorUserId")
                        .OnDelete(DeleteBehavior.Restrict)
                        .IsRequired();

                    b.HasOne("APQPDashboard.Models.APQPSection", "Section")
                        .WithMany("ApprovalRequests")
                        .HasForeignKey("SectionId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("ApproverUser");

                    b.Navigation("RequestorUser");

                    b.Navigation("Section");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_Assumption", b =>
                {
                    b.HasOne("APQPDashboard.Models.APQPProject", "Project")
                        .WithMany("Phase1_Assumptions")
                        .HasForeignKey("ProjectId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Project");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_BuildSchedule", b =>
                {
                    b.HasOne("APQPDashboard.Models.Phase1_VoiceOfCustomer", "VoiceOfCustomer")
                        .WithMany("BuildSchedules")
                        .HasForeignKey("VoiceOfCustomerId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("VoiceOfCustomer");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_Conclusion", b =>
                {
                    b.HasOne("APQPDashboard.Models.APQPProject", "Project")
                        .WithOne("Phase1_Conclusion")
                        .HasForeignKey("APQPDashboard.Models.Phase1_Conclusion", "ProjectId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Project");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_ItemRemark", b =>
                {
                    b.HasOne("APQPDashboard.Models.APQPProject", "Project")
                        .WithMany("Phase1_ItemRemarks")
                        .HasForeignKey("ProjectId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Project");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_ShipmentSchedule", b =>
                {
                    b.HasOne("APQPDashboard.Models.Phase1_VoiceOfCustomer", "VoiceOfCustomer")
                        .WithMany("ShipmentSchedules")
                        .HasForeignKey("VoiceOfCustomerId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("VoiceOfCustomer");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_VoiceOfCustomer", b =>
                {
                    b.HasOne("APQPDashboard.Models.APQPProject", "Project")
                        .WithOne("Phase1_VoiceOfCustomer")
                        .HasForeignKey("APQPDashboard.Models.Phase1_VoiceOfCustomer", "ProjectId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Project");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase2_Conclusion", b =>
                {
                    b.HasOne("APQPDashboard.Models.APQPProject", "Project")
                        .WithOne("Phase2_Conclusion")
                        .HasForeignKey("APQPDashboard.Models.Phase2_Conclusion", "ProjectId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Project");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_BuildDetail", b =>
                {
                    b.HasOne("APQPDashboard.Models.APQPProject", "Project")
                        .WithOne("Phase3_BuildDetail")
                        .HasForeignKey("APQPDashboard.Models.Phase3_BuildDetail", "ProjectId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Project");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_BuildStage", b =>
                {
                    b.HasOne("APQPDashboard.Models.Phase3_BuildDetail", "BuildDetail")
                        .WithMany("BuildStages")
                        .HasForeignKey("BuildDetailId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("BuildDetail");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_Conclusion", b =>
                {
                    b.HasOne("APQPDashboard.Models.APQPProject", "Project")
                        .WithOne("Phase3_Conclusion")
                        .HasForeignKey("APQPDashboard.Models.Phase3_Conclusion", "ProjectId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Project");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_Shipment", b =>
                {
                    b.HasOne("APQPDashboard.Models.Phase3_BuildDetail", "BuildDetail")
                        .WithMany("Shipments")
                        .HasForeignKey("BuildDetailId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("BuildDetail");
                });

            modelBuilder.Entity("APQPDashboard.Models.User", b =>
                {
                    b.HasOne("APQPDashboard.Models.Department", "Department")
                        .WithMany()
                        .HasForeignKey("DepartmentId");

                    b.HasOne("APQPDashboard.Models.Role", "Role")
                        .WithMany("Users")
                        .HasForeignKey("RoleId")
                        .OnDelete(DeleteBehavior.Cascade)
                        .IsRequired();

                    b.Navigation("Department");

                    b.Navigation("Role");
                });

            modelBuilder.Entity("APQPDashboard.Models.APQPProject", b =>
                {
                    b.Navigation("Phase1_Assumptions");

                    b.Navigation("Phase1_Conclusion");

                    b.Navigation("Phase1_ItemRemarks");

                    b.Navigation("Phase1_VoiceOfCustomer");

                    b.Navigation("Phase2_Conclusion");

                    b.Navigation("Phase3_BuildDetail");

                    b.Navigation("Phase3_Conclusion");
                });

            modelBuilder.Entity("APQPDashboard.Models.APQPSection", b =>
                {
                    b.Navigation("ApprovalRequests");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase1_VoiceOfCustomer", b =>
                {
                    b.Navigation("BuildSchedules");

                    b.Navigation("ShipmentSchedules");
                });

            modelBuilder.Entity("APQPDashboard.Models.Phase3_BuildDetail", b =>
                {
                    b.Navigation("BuildStages");

                    b.Navigation("Shipments");
                });

            modelBuilder.Entity("APQPDashboard.Models.Role", b =>
                {
                    b.Navigation("Users");
                });
#pragma warning restore 612, 618
        }
    }
}
