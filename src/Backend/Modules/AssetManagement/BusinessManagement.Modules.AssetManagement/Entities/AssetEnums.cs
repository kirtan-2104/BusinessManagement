namespace BusinessManagement.Modules.AssetManagement.Entities;

// ─── Asset Classification ────────────────────────────────────
public enum AssetCategory { Land, Building, Plant, Machinery, Furniture, Vehicle, Computer, Software, Other }
public enum AssetStatus { Active, Disposed, UnderMaintenance, Scrapped, Impaired, Transferred }
public enum AssetCondition { New, Good, Fair, Poor }

// ─── Depreciation ────────────────────────────────────────────
public enum DepreciationMethod { StraightLine, WrittenDownValue, UnitsOfProduction, DoubleDeclining }
public enum DepreciationFrequency { Monthly, Quarterly, Annually }

// ─── Disposal ────────────────────────────────────────────────
public enum DisposalType { Sale, Scrap, Donation, WriteOff, Exchange }
public enum DisposalStatus { Pending, Approved, Completed }

// ─── Maintenance ─────────────────────────────────────────────
public enum MaintenanceType { Preventive, Corrective, Predictive, Emergency }
public enum MaintenanceStatus { Scheduled, InProgress, Completed, Cancelled }

// ─── Insurance ───────────────────────────────────────────────
public enum InsurancePolicyStatus { Active, Expired, Renewed, Cancelled }
