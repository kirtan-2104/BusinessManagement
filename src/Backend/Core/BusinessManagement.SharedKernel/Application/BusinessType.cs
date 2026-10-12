namespace BusinessManagement.SharedKernel.Application;

/// <summary>
/// Supported SME business types in the platform.
/// Configures module activation, terminology, and UI workflows per tenant.
/// </summary>
public enum BusinessType
{
    Trading = 1,          // Wholesale, Commodity, Raw Material / Plastic Trading
    Retail = 2,           // POS, Retail Counter, Barcode
    Manufacturing = 3,    // Production, BOM, WIP
    Services = 4,         // Projects, Timesheet, Milestone billing
    Restaurant = 5,       // Tables, KOT, Kitchen, Recipes
    RealEstate = 6,       // Properties, Leases, Maintenance
    Logistics = 7,        // Fleet, Trips, Freight, POD
    Agriculture = 8,      // Crop, Lot, Cold storage, Mandi
    ImportExport = 9      // LC, Shipping, Duty, Forex
}
