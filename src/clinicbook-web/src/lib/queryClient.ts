import { QueryClient } from '@tanstack/react-query';

export const queryKeys = {
  auth: ['auth'] as const,
  clinics: ['clinics'] as const,
  specialties: ['specialties'] as const,
  services: ['services'] as const,
  providers: ['providers'] as const,
  provider: (id: string) => ['providers', id] as const,
  schedule: (id: string) => ['providers', id, 'schedule'] as const,
  timeOff: (id: string) => ['providers', id, 'time-off'] as const,
  slots: (providerId: string, date: string, serviceId: string) =>
    ['providers', providerId, 'slots', date, serviceId] as const,
  appointments: ['appointments'] as const,
  providerAppointments: ['appointments', 'provider'] as const,
  appointment: (id: string) => ['appointments', id] as const,
  notes: (appointmentId: string) => ['appointments', appointmentId, 'notes'] as const,
  attachments: (appointmentId: string) => ['appointments', appointmentId, 'attachments'] as const,
  notifications: ['notifications'] as const,
  preferences: ['notifications', 'preferences'] as const,
  adminOverview: ['admin', 'reports', 'overview'] as const,
  adminRevenue: ['admin', 'reports', 'revenue'] as const,
  adminNoShows: ['admin', 'reports', 'no-shows'] as const,
  adminUtilization: ['admin', 'reports', 'utilization'] as const,
  auditLogs: ['admin', 'audit-logs'] as const,
  adminUsers: ['admin', 'users'] as const
};

export function createQueryClient(): QueryClient {
  return new QueryClient({
    defaultOptions: {
      queries: {
        staleTime: 30_000,
        retry: (failureCount, error) => {
          const status = (error as { response?: { status?: number } }).response?.status;
          if (status && status >= 400 && status < 500) {
            return false;
          }
          return failureCount < 2;
        },
        refetchOnWindowFocus: false
      },
      mutations: {
        retry: false
      }
    }
  });
}
