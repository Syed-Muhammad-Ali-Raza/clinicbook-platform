import { apiClient, buildQuery, createIdempotencyKey } from './apiClient';
import type {
  AdminUserDto,
  AppointmentDto,
  AttachmentDto,
  AuditLogDto,
  AuthResult,
  AuthUser,
  CheckoutResponse,
  ClinicDto,
  DashboardSummaryDto,
  MedicalNoteDto,
  NoShowReportDto,
  NotificationDto,
  NotificationPreferencesDto,
  PagedResult,
  ProviderDto,
  ProviderScheduleDto,
  RevenueReportDto,
  ServiceDto,
  SlotAvailabilityDto,
  SpecialtyDto,
  TimeOffDto,
  UtilizationReportDto
} from './types';

export interface LoginRequest {
  email: string;
  password: string;
  twoFactorCode?: string;
  recoveryCode?: string;
}

export interface RegisterRequest {
  email: string;
  password: string;
  firstName: string;
  lastName: string;
  phoneNumber?: string;
}

export interface HoldSlotRequest {
  providerId: string;
  serviceId: string;
  startUtc: string;
}

export interface UpdateUserRequest {
  roles: string[];
  clinicId?: string | null;
  isActive: boolean;
}

export interface UpdateClinicRequest {
  name: string;
  address?: string | null;
  phone?: string | null;
  email?: string | null;
  timeZone: string;
  isActive: boolean;
}

export const authApi = {
  async getMe(): Promise<AuthUser> {
    const response = await apiClient.get<{ user: AuthUser }>('/auth/me');
    return response.data.user;
  },
  async login(request: LoginRequest): Promise<AuthResult> {
    const response = await apiClient.post<
      AuthResult & { mfaRequiredReason?: string; message?: string }
    >('/auth/login', request);
    return {
      ...response.data,
      reason: response.data.reason ?? response.data.mfaRequiredReason
    };
  },
  async register(request: RegisterRequest): Promise<AuthResult> {
    const response = await apiClient.post<AuthResult>('/auth/register', request);
    return response.data;
  },
  async logout(): Promise<void> {
    await apiClient.post('/auth/logout');
  },
  async refresh(): Promise<AuthResult> {
    const response = await apiClient.post<AuthResult>('/auth/refresh');
    return response.data;
  },
  async verifyEmail(userId: string, token: string): Promise<void> {
    await apiClient.post('/auth/verify-email', { userId, token });
  },
  async forgotPassword(email: string): Promise<string> {
    const response = await apiClient.post<{ message: string }>('/auth/forgot-password', { email });
    return response.data.message;
  },
  async resetPassword(userId: string, token: string, newPassword: string): Promise<void> {
    await apiClient.post('/auth/reset-password', { userId, token, newPassword });
  },
  async getMfaSetup(): Promise<{ sharedKey: string; authenticatorUri: string }> {
    const response = await apiClient.get<{ sharedKey: string; authenticatorUri: string }>(
      '/auth/mfa/setup'
    );
    return response.data;
  },
  async enableMfa(code: string): Promise<string[]> {
    const response = await apiClient.post<{ recoveryCodes: string[] }>('/auth/mfa/enable', {
      code
    });
    return response.data.recoveryCodes;
  },
  async disableMfa(code: string): Promise<void> {
    await apiClient.post('/auth/mfa/disable', { code });
  }
};

export const catalogApi = {
  async listClinics(search?: string, page = 1, pageSize = 100): Promise<PagedResult<ClinicDto>> {
    const response = await apiClient.get<PagedResult<ClinicDto>>(
      `/clinics${buildQuery({ search, page, pageSize })}`
    );
    return response.data;
  },
  async listSpecialties(): Promise<SpecialtyDto[]> {
    const response = await apiClient.get<SpecialtyDto[]>('/specialties');
    return response.data;
  },
  async listServices(clinicId?: string, providerId?: string): Promise<ServiceDto[]> {
    const response = await apiClient.get<PagedResult<ServiceDto>>(
      `/services${buildQuery({ clinicId, providerId, pageSize: 100 })}`
    );
    return response.data.items;
  },
  async listProviders(params: {
    search?: string;
    clinicId?: string;
    specialtyId?: string;
    page?: number;
    pageSize?: number;
  }): Promise<PagedResult<ProviderDto>> {
    const response = await apiClient.get<PagedResult<ProviderDto>>(
      `/providers${buildQuery({ ...params, pageSize: params.pageSize ?? 12 })}`
    );
    return response.data;
  },
  async getProvider(id: string): Promise<ProviderDto> {
    const response = await apiClient.get<ProviderDto>(`/providers/${id}`);
    return response.data;
  },
  async getSchedule(id: string): Promise<ProviderScheduleDto> {
    const response = await apiClient.get<ProviderScheduleDto>(`/providers/${id}/schedule`);
    return response.data;
  },
  async listTimeOff(id: string): Promise<TimeOffDto[]> {
    const response = await apiClient.get<TimeOffDto[]>(`/providers/${id}/time-off`);
    return response.data;
  },
  async createTimeOff(
    id: string,
    request: { startUtc: string; endUtc: string; reason?: string }
  ): Promise<TimeOffDto> {
    const response = await apiClient.post<TimeOffDto>(`/providers/${id}/time-off`, request);
    return response.data;
  },
  async deleteTimeOff(id: string, timeOffId: string): Promise<void> {
    await apiClient.delete(`/providers/${id}/time-off/${timeOffId}`);
  },
  async getSlots(
    providerId: string,
    date: string,
    serviceId: string,
    timeZone?: string
  ): Promise<SlotAvailabilityDto> {
    const response = await apiClient.get<SlotAvailabilityDto>(
      `/providers/${providerId}/slots${buildQuery({ date, serviceId, timeZone })}`
    );
    return response.data;
  }
};

export const appointmentsApi = {
  async hold(request: HoldSlotRequest): Promise<AppointmentDto> {
    const response = await apiClient.post<AppointmentDto>('/appointments/hold', request, {
      headers: { 'Idempotency-Key': createIdempotencyKey() }
    });
    return response.data;
  },
  async confirm(id: string): Promise<AppointmentDto> {
    const response = await apiClient.post<AppointmentDto>(`/appointments/${id}/confirm`);
    return response.data;
  },
  async cancel(id: string, reason: string): Promise<AppointmentDto> {
    const response = await apiClient.post<AppointmentDto>(`/appointments/${id}/cancel`, { reason });
    return response.data;
  },
  async reschedule(id: string, startUtc: string): Promise<AppointmentDto> {
    const response = await apiClient.post<AppointmentDto>(`/appointments/${id}/reschedule`, {
      startUtc
    });
    return response.data;
  },
  async listMine(page = 1, pageSize = 20): Promise<PagedResult<AppointmentDto>> {
    const response = await apiClient.get<PagedResult<AppointmentDto>>(
      `/appointments${buildQuery({ page, pageSize })}`
    );
    return response.data;
  },
  async getById(id: string): Promise<AppointmentDto> {
    const response = await apiClient.get<AppointmentDto>(`/appointments/${id}`);
    return response.data;
  }
};

export const paymentsApi = {
  async checkout(appointmentId: string): Promise<CheckoutResponse> {
    const response = await apiClient.post<CheckoutResponse>(
      '/payments/checkout',
      { appointmentId },
      { headers: { 'Idempotency-Key': createIdempotencyKey() } }
    );
    return response.data;
  }
};

export const adminApi = {
  async getOverview(fromUtc?: string, toUtc?: string, clinicId?: string) {
    const response = await apiClient.get<DashboardSummaryDto>(
      `/admin/reports/overview${buildQuery({ fromUtc, toUtc, clinicId })}`
    );
    return response.data;
  },
  async getRevenue(fromUtc?: string, toUtc?: string, clinicId?: string) {
    const response = await apiClient.get<RevenueReportDto>(
      `/admin/reports/revenue${buildQuery({ fromUtc, toUtc, clinicId })}`
    );
    return response.data;
  },
  async getNoShows(fromUtc?: string, toUtc?: string, clinicId?: string) {
    const response = await apiClient.get<NoShowReportDto>(
      `/admin/reports/no-shows${buildQuery({ fromUtc, toUtc, clinicId })}`
    );
    return response.data;
  },
  async getUtilization(fromUtc?: string, toUtc?: string, clinicId?: string, providerId?: string) {
    const response = await apiClient.get<UtilizationReportDto>(
      `/admin/reports/utilization${buildQuery({ fromUtc, toUtc, clinicId, providerId })}`
    );
    return response.data;
  },
  async listAuditLogs(params: {
    fromUtc?: string;
    toUtc?: string;
    userId?: string;
    action?: string;
    outcome?: string;
    entityType?: string;
    entityId?: string;
    page?: number;
    pageSize?: number;
  }): Promise<PagedResult<AuditLogDto>> {
    const response = await apiClient.get<PagedResult<AuditLogDto>>(
      `/admin/audit-logs${buildQuery(params)}`
    );
    return response.data;
  },
  async listUsers(params: {
    search?: string;
    role?: string;
    clinicId?: string;
    isActive?: boolean;
    page?: number;
    pageSize?: number;
  }): Promise<PagedResult<AdminUserDto>> {
    const response = await apiClient.get<PagedResult<AdminUserDto>>(
      `/admin/users${buildQuery(params)}`
    );
    return response.data;
  },
  async updateUser(id: string, request: UpdateUserRequest): Promise<AdminUserDto> {
    const response = await apiClient.put<AdminUserDto>(`/admin/users/${id}`, request);
    return response.data;
  },
  async updateClinic(id: string, request: UpdateClinicRequest): Promise<ClinicDto> {
    const response = await apiClient.put<ClinicDto>(`/admin/clinics/${id}`, request);
    return response.data;
  },
  async deleteClinic(id: string): Promise<void> {
    await apiClient.delete(`/admin/clinics/${id}`);
  }
};

export const notificationsApi = {
  async list(page = 1, pageSize = 20): Promise<PagedResult<NotificationDto>> {
    const response = await apiClient.get<PagedResult<NotificationDto>>(
      `/notifications${buildQuery({ page, pageSize })}`
    );
    return response.data;
  },
  async getPreferences(): Promise<NotificationPreferencesDto> {
    const response = await apiClient.get<NotificationPreferencesDto>('/notifications/preferences');
    return response.data;
  },
  async updatePreferences(
    request: NotificationPreferencesDto
  ): Promise<NotificationPreferencesDto> {
    const response = await apiClient.put<NotificationPreferencesDto>(
      '/notifications/preferences',
      request
    );
    return response.data;
  },
  async markRead(id: string): Promise<void> {
    await apiClient.post(`/notifications/${id}/read`);
  }
};

export const recordsApi = {
  async listNotes(
    appointmentId: string,
    page = 1,
    pageSize = 20
  ): Promise<PagedResult<MedicalNoteDto>> {
    const response = await apiClient.get<PagedResult<MedicalNoteDto>>(
      `/appointments/${appointmentId}/medical-notes${buildQuery({ page, pageSize })}`
    );
    return response.data;
  },
  async createNote(appointmentId: string, title: string, content: string): Promise<MedicalNoteDto> {
    const response = await apiClient.post<MedicalNoteDto>(
      `/appointments/${appointmentId}/medical-notes`,
      { title, content }
    );
    return response.data;
  },
  async listAttachments(
    appointmentId: string,
    page = 1,
    pageSize = 20
  ): Promise<PagedResult<AttachmentDto>> {
    const response = await apiClient.get<PagedResult<AttachmentDto>>(
      `/appointments/${appointmentId}/attachments${buildQuery({ page, pageSize })}`
    );
    return response.data;
  },
  async uploadAttachment(appointmentId: string, file: File): Promise<AttachmentDto> {
    const body = new FormData();
    body.append('file', file);
    const response = await apiClient.post<AttachmentDto>(
      `/appointments/${appointmentId}/attachments`,
      body,
      { headers: { 'Idempotency-Key': createIdempotencyKey() } }
    );
    return response.data;
  },
  async getDownloadUrl(appointmentId: string, attachmentId: string): Promise<string> {
    const response = await apiClient.get<string>(
      `/appointments/${appointmentId}/attachments/${attachmentId}/download-url`
    );
    return response.data;
  }
};
