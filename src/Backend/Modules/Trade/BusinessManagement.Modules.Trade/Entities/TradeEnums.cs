namespace BusinessManagement.Modules.Trade.Entities;

public enum TradeDirection
{
    Import = 1,
    Export = 2
}

public enum Incoterm
{
    FOB = 1, // Free On Board
    CIF = 2, // Cost, Insurance & Freight
    EXW = 3, // Ex Works
    CFR = 4, // Cost and Freight
    DDP = 5, // Delivered Duty Paid
    CIP = 6, // Carriage and Insurance Paid
    DAP = 7, // Delivered At Place
    FAS = 8, // Free Alongside Ship
    FCA = 9  // Free Carrier
}

public enum LetterOfCreditStatus
{
    Draft = 1,
    Applied = 2,
    Issued = 3,
    Negotiated = 4,
    Settled = 5,
    Expired = 6,
    Cancelled = 7
}

public enum CustomsDeclarationType
{
    BillOfEntry = 1, // Import
    ShippingBill = 2  // Export
}

public enum CustomsClearanceStatus
{
    Draft = 1,
    PendingFiling = 2,
    UnderAssessment = 3,
    DutyPaid = 4,
    ClearedForHomeConsumption = 5,
    ExportClearanceGranted = 6,
    Detained = 7
}

public enum ConsignmentStatus
{
    Booked = 1,
    InTransit = 2,
    ArrivedPort = 3,
    CustomsCleared = 4,
    Delivered = 5,
    Cancelled = 6
}

public enum ContainerType
{
    TwentyFootDry = 1,
    FortyFootDry = 2,
    FortyFootHighCube = 3,
    ReeferTwenty = 4,
    ReeferForty = 5,
    OpenTop = 6
}

public enum ContainerStatus
{
    GateIn = 1,
    LoadedOnVessel = 2,
    InTransit = 3,
    DischargedAtPort = 4,
    CustomsHold = 5,
    GateOutDelivered = 6
}

public enum HedgingType
{
    Spot = 1,
    Forward = 2,
    Option = 3
}
