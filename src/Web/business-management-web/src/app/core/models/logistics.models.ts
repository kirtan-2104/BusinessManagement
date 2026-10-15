export enum VehicleType {
  Truck = 1,
  Trailer = 2,
  Van = 3,
  ContainerCarrier = 4,
  Tanker = 5,
  Flatbed = 6
}

export enum VehicleStatus {
  Available = 1,
  Dispatched = 2,
  InMaintenance = 3,
  Decommissioned = 4
}

export enum DriverStatus {
  Available = 1,
  OnTrip = 2,
  OnLeave = 3,
  Suspended = 4
}

export enum LicenseType {
  HeavyCommercial = 1,
  MediumCommercial = 2,
  LightCommercial = 3
}

export enum TripStatus {
  Planned = 1,
  Dispatched = 2,
  InTransit = 3,
  Arrived = 4,
  Delivered = 5,
  Completed = 6,
  Cancelled = 7
}

export enum StopType {
  Pickup = 1,
  Delivery = 2,
  Waypoint = 3
}

export enum StopStatus {
  Pending = 1,
  Reached = 2,
  Completed = 3,
  Skipped = 4
}

export enum FuelType {
  Diesel = 1,
  Electric = 2,
  CNG = 3,
  Petrol = 4
}

export interface VehicleDto {
  id: string;
  vehicleNumber: string;
  plateNumber: string;
  vehicleType: VehicleType;
  make: string;
  model: string;
  year: number;
  fuelType: FuelType;
  payloadCapacityKg: number;
  volumeCapacityCbm: number;
  currentOdometerKm: number;
  status: VehicleStatus;
  insuranceExpiryDate?: string;
  fitnessCertificateExpiryDate?: string;
  notes?: string;
}

export interface DriverDto {
  id: string;
  driverCode: string;
  fullName: string;
  contactPhone: string;
  licenseNumber: string;
  licenseType: LicenseType;
  licenseExpiryDate: string;
  status: DriverStatus;
  currentTripId?: string;
  notes?: string;
}

export interface ConsignmentDto {
  id: string;
  consignmentNumber: string;
  tripId?: string;
  consignorPartyId: string;
  consignorName: string;
  originAddress: string;
  consigneePartyId: string;
  consigneeName: string;
  destinationAddress: string;
  cargoDescription: string;
  weightKg: number;
  volumeCbm: number;
  declaredValue: number;
  salesOrderId?: string;
  deliveryNoteId?: string;
  isDelivered: boolean;
  deliveredAt?: string;
}

export interface TripStopDto {
  id: string;
  tripId: string;
  stopSequence: number;
  stopType: StopType;
  locationName: string;
  address: string;
  scheduledArrival?: string;
  scheduledDeparture?: string;
  actualArrival?: string;
  actualDeparture?: string;
  status: StopStatus;
  notes?: string;
}

export interface TripDto {
  id: string;
  tripNumber: string;
  vehicleId: string;
  vehicleNumber: string;
  driverId: string;
  driverName: string;
  status: TripStatus;
  estimatedDepartureDate: string;
  actualDepartureDate?: string;
  estimatedArrivalDate: string;
  actualArrivalDate?: string;
  startOdometerKm: number;
  endOdometerKm: number;
  totalDistanceKm: number;
  originLocation: string;
  destinationLocation: string;
  routeNotes?: string;
  isPodConfirmed: boolean;
  podReceiverName?: string;
  podReceiverPhone?: string;
  podDeliveredAt?: string;
  podSignatureUrl?: string;
  podRemarks?: string;
  totalCargoWeightKg: number;
  totalCargoVolumeCbm: number;
  stops: TripStopDto[];
  consignments: ConsignmentDto[];
}

export interface FreightInvoiceDto {
  id: string;
  invoiceNumber: string;
  tripId: string;
  tripNumber: string;
  customerPartyId: string;
  customerName: string;
  invoiceDate: string;
  baseFreightRate: number;
  fuelSurcharge: number;
  tollCharges: number;
  loadingUnloadingCharges: number;
  detentionCharges: number;
  totalFreightAmount: number;
  isInvoiced: boolean;
  salesInvoiceId?: string;
  notes?: string;
}

export interface FuelLogDto {
  id: string;
  vehicleId: string;
  vehicleNumber: string;
  driverId: string;
  driverName: string;
  tripId?: string;
  logDate: string;
  fuelQuantityLiters: number;
  ratePerLiter: number;
  totalCost: number;
  odometerKm: number;
  fuelStationName: string;
  receiptNumber?: string;
}

export interface FleetMaintenanceRecordDto {
  id: string;
  vehicleId: string;
  vehicleNumber: string;
  maintenanceDate: string;
  serviceType: string;
  cost: number;
  odometerKm: number;
  serviceProviderName: string;
  invoiceNumber?: string;
  description?: string;
}

// Request models
export interface CreateVehicleRequest {
  vehicleNumber: string;
  plateNumber: string;
  vehicleType: VehicleType;
  make: string;
  model: string;
  year: number;
  fuelType: FuelType;
  payloadCapacityKg: number;
  volumeCapacityCbm: number;
  currentOdometerKm: number;
  insuranceExpiryDate?: string;
  fitnessCertificateExpiryDate?: string;
  notes?: string;
}

export interface UpdateVehicleRequest {
  plateNumber: string;
  vehicleType: VehicleType;
  make: string;
  model: string;
  year: number;
  fuelType: FuelType;
  payloadCapacityKg: number;
  volumeCapacityCbm: number;
  notes?: string;
}

export interface CreateDriverRequest {
  driverCode: string;
  fullName: string;
  contactPhone: string;
  licenseNumber: string;
  licenseType: LicenseType;
  licenseExpiryDate: string;
  notes?: string;
}

export interface UpdateDriverRequest {
  fullName: string;
  contactPhone: string;
  licenseNumber: string;
  licenseType: LicenseType;
  licenseExpiryDate: string;
  notes?: string;
}

export interface CreateConsignmentRequest {
  consignmentNumber: string;
  consignorPartyId: string;
  consignorName: string;
  originAddress: string;
  consigneePartyId: string;
  consigneeName: string;
  destinationAddress: string;
  cargoDescription: string;
  weightKg: number;
  volumeCbm: number;
  declaredValue: number;
  salesOrderId?: string;
  deliveryNoteId?: string;
}

export interface CreateTripStopRequest {
  stopSequence: number;
  stopType: StopType;
  locationName: string;
  address: string;
  scheduledArrival?: string;
  scheduledDeparture?: string;
  notes?: string;
}

export interface CreateTripRequest {
  vehicleId: string;
  driverId: string;
  originLocation: string;
  destinationLocation: string;
  estimatedDepartureDate: string;
  estimatedArrivalDate: string;
  routeNotes?: string;
  stops?: CreateTripStopRequest[];
  consignmentIds?: string[];
}

export interface DispatchTripRequest {
  startOdometer: number;
  departureTime: string;
}

export interface RecordProofOfDeliveryRequest {
  receiverName: string;
  receiverPhone?: string;
  deliveredAt?: string;
  signatureUrl?: string;
  remarks?: string;
}

export interface CompleteTripRequest {
  endOdometer: number;
  completionTime: string;
}

export interface CreateFreightInvoiceRequest {
  tripId: string;
  customerPartyId: string;
  customerName: string;
  invoiceDate: string;
  baseFreightRate: number;
  fuelSurcharge: number;
  tollCharges: number;
  loadingUnloadingCharges: number;
  detentionCharges: number;
  notes?: string;
}

export interface LogFuelRequest {
  vehicleId: string;
  driverId: string;
  logDate: string;
  fuelQuantityLiters: number;
  ratePerLiter: number;
  odometerKm: number;
  fuelStationName: string;
  receiptNumber?: string;
  tripId?: string;
}

export interface LogFleetMaintenanceRequest {
  vehicleId: string;
  maintenanceDate: string;
  serviceType: string;
  cost: number;
  odometerKm: number;
  serviceProviderName: string;
  invoiceNumber?: string;
  description?: string;
}
