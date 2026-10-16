export enum TradeDirection {
  Import = 1,
  Export = 2
}

export enum Incoterm {
  FOB = 1,
  CIF = 2,
  EXW = 3,
  CFR = 4,
  DDP = 5,
  CIP = 6,
  DAP = 7,
  FAS = 8,
  FCA = 9
}

export enum LetterOfCreditStatus {
  Draft = 1,
  Applied = 2,
  Issued = 3,
  Negotiated = 4,
  Settled = 5,
  Expired = 6,
  Cancelled = 7
}

export enum CustomsDeclarationType {
  BillOfEntry = 1,
  ShippingBill = 2
}

export enum CustomsClearanceStatus {
  Draft = 1,
  PendingFiling = 2,
  UnderAssessment = 3,
  DutyPaid = 4,
  ClearedForHomeConsumption = 5,
  ExportClearanceGranted = 6,
  Detained = 7
}

export enum ConsignmentStatus {
  Booked = 1,
  InTransit = 2,
  ArrivedPort = 3,
  CustomsCleared = 4,
  Delivered = 5,
  Cancelled = 6
}

export enum ContainerType {
  TwentyFootDry = 1,
  FortyFootDry = 2,
  FortyFootHighCube = 3,
  ReeferTwenty = 4,
  ReeferForty = 5,
  OpenTop = 6
}

export enum ContainerStatus {
  GateIn = 1,
  LoadedOnVessel = 2,
  InTransit = 3,
  DischargedAtPort = 4,
  CustomsHold = 5,
  GateOutDelivered = 6
}

export enum HedgingType {
  Spot = 1,
  Forward = 2,
  Option = 3
}

export interface LetterOfCreditDto {
  id: string;
  lcNumber: string;
  direction: TradeDirection;
  issueDate: string;
  expiryDate: string;
  issuingBank: string;
  advisingBank: string;
  applicantPartyId: string;
  applicantName: string;
  beneficiaryPartyId: string;
  beneficiaryName: string;
  currency: string;
  amount: number;
  utilizedAmount: number;
  remainingAmount: number;
  status: LetterOfCreditStatus;
  tenorDays: number;
  isRevolving: boolean;
  termsAndConditions?: string | null;
  createdUtc: string;
}

export interface CreateLetterOfCreditRequest {
  lcNumber: string;
  direction: TradeDirection;
  issueDate: string;
  expiryDate: string;
  issuingBank: string;
  advisingBank: string;
  applicantPartyId: string;
  applicantName: string;
  beneficiaryPartyId: string;
  beneficiaryName: string;
  currency: string;
  amount: number;
  tenorDays: number;
  isRevolving: boolean;
  termsAndConditions?: string | null;
}

export interface UtilizeLetterOfCreditRequest {
  drawingAmount: number;
}

export interface CancelLetterOfCreditRequest {
  reason: string;
}

export interface CustomsDeclarationDto {
  id: string;
  declarationNumber: string;
  declarationType: CustomsDeclarationType;
  filingDate: string;
  portOfClearance: string;
  hsCode: string;
  goodsDescription: string;
  currency: string;
  assessableValueForeignCurrency: number;
  exchangeRate: number;
  assessableValueLocalCurrency: number;
  basicCustomsDutyRate: number;
  basicCustomsDutyAmount: number;
  socialWelfareSurchargeRate: number;
  socialWelfareSurchargeAmount: number;
  igstRate: number;
  igstAmount: number;
  antiDumpingDutyAmount: number;
  totalDutyPayable: number;
  dutyPaymentReference?: string | null;
  dutyPaidDate?: string | null;
  clearedDate?: string | null;
  status: CustomsClearanceStatus;
  inspectorRemarks?: string | null;
  consignmentId?: string | null;
  createdUtc: string;
}

export interface CreateCustomsDeclarationRequest {
  declarationNumber: string;
  declarationType: CustomsDeclarationType;
  filingDate: string;
  portOfClearance: string;
  hsCode: string;
  goodsDescription: string;
  currency: string;
  assessableValueForeignCurrency: number;
  exchangeRate: number;
  basicCustomsDutyRate: number;
  socialWelfareSurchargeRate: number;
  igstRate: number;
  antiDumpingDutyAmount: number;
  consignmentId?: string | null;
}

export interface PayDutyRequest {
  paymentReference: string;
  paidDate: string;
}

export interface GrantCustomsClearanceRequest {
  inspectorRemarks: string;
  clearedDate: string;
}

export interface ShippingContainerDto {
  id: string;
  shippingConsignmentId: string;
  containerNumber: string;
  type: ContainerType;
  sealNumber: string;
  payloadWeightKg: number;
  tareWeightKg: number;
  status: ContainerStatus;
  currentLocation: string;
  lastStatusUpdateUtc: string;
  statusNotes?: string | null;
}

export interface ShippingConsignmentDto {
  id: string;
  consignmentNumber: string;
  direction: TradeDirection;
  billOfLadingOrAWB: string;
  carrierName: string;
  vesselOrFlightNumber: string;
  portOfLoading: string;
  portOfDischarge: string;
  estimatedDepartureDate: string;
  actualDepartureDate?: string | null;
  estimatedArrivalDate: string;
  actualArrivalDate?: string | null;
  incoterm: Incoterm;
  grossWeightKg: number;
  volumeCbm: number;
  letterOfCreditId?: string | null;
  customsDeclarationId?: string | null;
  status: ConsignmentStatus;
  createdUtc: string;
  containers: ShippingContainerDto[];
}

export interface CreateShippingConsignmentRequest {
  consignmentNumber: string;
  direction: TradeDirection;
  billOfLadingOrAWB: string;
  carrierName: string;
  vesselOrFlightNumber: string;
  portOfLoading: string;
  portOfDischarge: string;
  estimatedDepartureDate: string;
  estimatedArrivalDate: string;
  incoterm: Incoterm;
  grossWeightKg: number;
  volumeCbm: number;
  letterOfCreditId?: string | null;
  customsDeclarationId?: string | null;
}

export interface AddContainerRequest {
  containerNumber: string;
  type: ContainerType;
  sealNumber: string;
  payloadWeightKg: number;
  tareWeightKg: number;
  initialLocation: string;
}

export interface UpdateContainerStatusRequest {
  status: ContainerStatus;
  currentLocation: string;
  notes?: string | null;
}

export interface UpdateConsignmentDepartureRequest {
  actualDepartureDate: string;
}

export interface UpdateConsignmentArrivalRequest {
  actualArrivalDate: string;
}

export interface ForexContractDto {
  id: string;
  contractReference: string;
  type: HedgingType;
  baseCurrency: string;
  quoteCurrency: string;
  notionalAmount: number;
  contractExchangeRate: number;
  valueDate: string;
  currentMarketSpotRate: number;
  unrealizedGainLoss: number;
  realizedGainLoss: number;
  isSettled: boolean;
  settledDate?: string | null;
  letterOfCreditId?: string | null;
  createdUtc: string;
}

export interface CreateForexContractRequest {
  contractReference: string;
  type: HedgingType;
  baseCurrency: string;
  quoteCurrency: string;
  notionalAmount: number;
  contractExchangeRate: number;
  valueDate: string;
  letterOfCreditId?: string | null;
}

export interface RevalueForexContractRequest {
  marketSpotRate: number;
}

export interface SettleForexContractRequest {
  finalSettlementRate: number;
  settledDate: string;
}
