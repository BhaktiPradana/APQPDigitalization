namespace APQPDashboard.Models.ViewModels
{
    public class PhaseDetailViewModel
    {
        public APQPProject Project { get; set; } = null!;
        public string PhaseName { get; set; } = string.Empty;
        public List<string> DefaultSections { get; set; } = new List<string>();
        public List<SectionViewModel> DisplaySections { get; set; } = new List<SectionViewModel>();

        public bool IsEditable { get; set; } = true;

        public Phase1_VoiceOfCustomer? VoCData { get; set; }
        public List<Phase1_BuildSchedule> BuildSchedules { get; set; } = new List<Phase1_BuildSchedule>();
        public List<Phase1_ShipmentSchedule> ShipmentSchedules { get; set; } = new List<Phase1_ShipmentSchedule>();
        public List<Phase1_Assumption> Assumptions { get; set; } = new List<Phase1_Assumption>();
        public Phase1_Conclusion? ConclusionData { get; set; }
        public List<Phase1_ItemRemark> ItemRemarks { get; set; } = new List<Phase1_ItemRemark>();

        public Phase2_Conclusion? ConclusionData_Phase2 { get; set; }

        public Phase3_BuildDetail? BuildDetailData { get; set; }
        public List<Phase3_BuildStage> BuildStages { get; set; } = new List<Phase3_BuildStage>();
        public List<Phase3_Shipment> Shipments { get; set; } = new List<Phase3_Shipment>();
        public Phase3_Conclusion? ConclusionData_Phase3 { get; set; }

        public bool IsManager { get; set; }
        public List<PhaseApproval> CurrentPhaseApprovals { get; set; } = new List<PhaseApproval>();
        public PhaseApproval? CurrentManagerApproval { get; set; }
    }
}
