namespace BusinessManagement.Finance.Tax.Entities;

public enum TaxRegime
{
    GST_India = 1,
    VAT_Standard = 2,
    SalesTax_US = 3,
    None = 4
}

public enum HsnSacType
{
    HSN = 1, // Goods (Harmonized System of Nomenclature)
    SAC = 2  // Services (Services Accounting Code)
}

public enum GstSupplyType
{
    IntraState = 1, // Within same state: CGST + SGST
    InterState = 2, // Between different states: IGST
    Export = 3,     // Outside India: Zero rated / with payment of IGST
    SEZ = 4         // Special Economic Zone
}
