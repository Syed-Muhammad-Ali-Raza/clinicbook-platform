export interface ProblemDetails {
  status?: number;
  title?: string;
  detail?: string;
  instance?: string;
  traceId?: string;
  errors?: Record<string, string[]>;
}

export interface PagedResult<T> {
  items: T[];
  totalCount: number;
  page: number;
  pageSize: number;
  totalPages: number;
  hasNextPage: boolean;
  hasPreviousPage: boolean;
}

export interface AuthUser {
  id: string;
  email: string;
  firstName?: string | null;
  lastName?: string | null;
  emailConfirmed: boolean;
  roles: string[];
  clinicId?: string | null;
  mfaEnabled?: boolean;
  twoFactorEnabled?: boolean;
}

export interface AuthResult {
  user?: AuthUser;
  message?: string;
  requiresMfa?: boolean;
  reason?: string;
  recoveryCodes?: string[];
  csrfToken?: string;
}

export interface ClinicDto {
  id: string;
  name: string;
  address?: string | null;
  phone?: string | null;
  email?: string | null;
  timeZone: string;
  isActive: boolean;
}

export interface SpecialtyDto {
  id: string;
  name: string;
}

export interface ServiceDto {
  id: string;
  name: string;
  durationMinutes: number;
  priceMinor: number;
  currencyCode: string;
  isActive: boolean;
}

export interface ProviderDto {
  id: string;
  clinicId: string;
  userId: string;
  displayName: string;
  bio?: string | null;
  isActive: boolean;
  acceptsNewPatients: boolean;
  specialties: SpecialtyDto[];
  services: ServiceDto[];
}

export interface ProviderScheduleBreakDto {
  id: string;
  startTime: string;
  endTime: string;
  label?: string | null;
}

export interface ProviderScheduleDayDto {
  id: string;
  dayOfWeek: number;
  startTime: string;
  endTime: string;
  isActive: boolean;
  breaks: ProviderScheduleBreakDto[];
}

export interface ProviderScheduleDto {
  providerId: string;
  days: ProviderScheduleDayDto[];
}

export interface TimeOffDto {
  id: string;
  providerId: string;
  startUtc: string;
  endUtc: string;
  reason?: string | null;
}

export interface SlotDto {
  startUtc: string;
  endUtc: string;
  displayStart: string;
  displayEnd: string;
  clinicLocalStart: string;
  clinicLocalEnd: string;
}

export interface SlotAvailabilityDto {
  providerId: string;
  date: string;
  serviceId: string;
  timeZoneId: string;
  slots: SlotDto[];
}

export type AppointmentStatus =
  'Held' | 'PendingPayment' | 'Confirmed' | 'Completed' | 'Cancelled' | 'NoShow' | 'Expired';

export interface AppointmentDto {
  id: string;
  clinicId: string;
  providerId: string;
  serviceId: string;
  patientId: string;
  startUtc: string;
  endUtc: string;
  status: AppointmentStatus;
  priceMinor: number;
  currencyCode: string;
  confirmedAtUtc?: string | null;
  cancellationReason?: string | null;
  rescheduleCount: number;
}

export interface CheckoutResponse {
  paymentId: string;
  checkoutUrl: string;
  status: string;
}

export interface MoneyDto {
  currencyCode: string;
  grossMinor: number;
  refundedMinor: number;
  netMinor: number;
}

export interface RevenuePointDto extends MoneyDto {
  dateUtc: string;
}

export interface DashboardSummaryDto {
  fromUtc: string;
  toUtc: string;
  clinicId?: string | null;
  revenueByCurrency: MoneyDto[];
  bookings: number;
  completedAppointments: number;
  utilizationPercent: number;
  noShowRatePercent: number;
}

export interface RevenueReportDto {
  fromUtc: string;
  toUtc: string;
  clinicId?: string | null;
  totalsByCurrency: MoneyDto[];
  points: RevenuePointDto[];
}

export interface NoShowReportDto {
  fromUtc: string;
  toUtc: string;
  clinicId?: string | null;
  completed: number;
  noShows: number;
  noShowRatePercent: number;
}

export interface UtilizationReportDto {
  fromUtc: string;
  toUtc: string;
  clinicId?: string | null;
  providerId?: string | null;
  bookedMinutes: number;
  availableMinutes: number;
  utilizationPercent: number;
}

export interface AuditLogDto {
  id: string;
  occurredAtUtc: string;
  userId?: string | null;
  action: string;
  entityType?: string | null;
  entityId?: string | null;
  outcome: string;
  details?: string | null;
  ipAddress?: string | null;
  traceId?: string | null;
}

export interface AdminUserDto {
  id: string;
  email: string;
  displayName?: string | null;
  clinicId?: string | null;
  isActive: boolean;
  emailConfirmed: boolean;
  roles: string[];
}

export interface NotificationDto {
  id: string;
  userId: string;
  channel: string;
  title: string;
  message: string;
  status: string;
  createdAtUtc: string;
  sentAtUtc?: string | null;
  readAtUtc?: string | null;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
}

export interface NotificationPreferencesDto {
  emailEnabled: boolean;
  smsEnabled: boolean;
  inAppEnabled: boolean;
  reminder24hEnabled: boolean;
  reminder2hEnabled: boolean;
}

export interface RealtimeNotification {
  id: string;
  userId: string;
  title: string;
  message: string;
  createdAtUtc: string;
  relatedEntityType?: string | null;
  relatedEntityId?: string | null;
}

export interface MedicalNoteDto {
  id: string;
  appointmentId: string;
  patientId: string;
  providerId: string;
  clinicId: string;
  title: string;
  content: string;
  createdAtUtc: string;
  updatedAtUtc?: string | null;
}

export interface AttachmentDto {
  id: string;
  appointmentId: string;
  patientId: string;
  providerId: string;
  clinicId: string;
  fileName: string;
  contentType: string;
  sizeBytes: number;
  sha256: string;
  scanStatus: string;
  createdAtUtc: string;
}
