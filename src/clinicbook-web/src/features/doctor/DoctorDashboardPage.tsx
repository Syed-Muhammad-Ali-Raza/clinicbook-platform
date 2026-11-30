import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState } from 'react';
import { useForm } from 'react-hook-form';
import { Link } from 'react-router-dom';
import { z } from 'zod';

import { FormField } from '../../components/FormField';
import { Alert, EmptyState, LoadingState, PageHeader } from '../../components/ui';
import { catalogApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { useAuth } from '../../lib/api/useAuth';
import { addDaysIsoDate, formatDateTimeUtc, todayIsoDate } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';

const timeOffSchema = z
  .object({
    startDate: z.string().min(1, 'Choose a start date.'),
    endDate: z.string().min(1, 'Choose an end date.'),
    reason: z.string().trim().max(200)
  })
  .refine((values) => values.endDate >= values.startDate, {
    message: 'End date must not be before start date.',
    path: ['endDate']
  });

type TimeOffValues = z.infer<typeof timeOffSchema>;

const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export function DoctorDashboardPage() {
  const { user } = useAuth();
  const queryClient = useQueryClient();
  const [previewDate, setPreviewDate] = useState(addDaysIsoDate(todayIsoDate(), 1));

  const providersQuery = useQuery({
    queryKey: queryKeys.providers,
    queryFn: () => catalogApi.listProviders({ pageSize: 100 })
  });
  const provider = providersQuery.data?.items.find((candidate) => candidate.userId === user?.id);
  const providerId = provider?.id ?? '';
  const serviceId = provider?.services.find((service) => service.isActive)?.id ?? '';

  const scheduleQuery = useQuery({
    queryKey: queryKeys.schedule(providerId),
    queryFn: () => catalogApi.getSchedule(providerId),
    enabled: Boolean(providerId)
  });
  const timeOffQuery = useQuery({
    queryKey: queryKeys.timeOff(providerId),
    queryFn: () => catalogApi.listTimeOff(providerId),
    enabled: Boolean(providerId)
  });
  const slotsQuery = useQuery({
    queryKey: queryKeys.slots(providerId, previewDate, serviceId),
    queryFn: () => catalogApi.getSlots(providerId, previewDate, serviceId),
    enabled: Boolean(providerId && serviceId && previewDate)
  });

  const invalidateTimeOff = () => {
    void queryClient.invalidateQueries({ queryKey: queryKeys.timeOff(providerId) });
    void queryClient.invalidateQueries({ queryKey: [...queryKeys.providers, providerId, 'slots'] });
  };
  const createTimeOff = useMutation({
    mutationFn: (values: TimeOffValues) =>
      catalogApi.createTimeOff(providerId, {
        startUtc: `${values.startDate}T00:00:00Z`,
        endUtc: `${values.endDate}T23:59:59Z`,
        reason: values.reason || undefined
      }),
    onSuccess: invalidateTimeOff
  });
  const deleteTimeOff = useMutation({
    mutationFn: (timeOffId: string) => catalogApi.deleteTimeOff(providerId, timeOffId),
    onSuccess: invalidateTimeOff
  });

  const form = useForm<TimeOffValues>({
    resolver: zodResolver(timeOffSchema),
    defaultValues: {
      startDate: todayIsoDate(),
      endDate: addDaysIsoDate(todayIsoDate(), 1),
      reason: ''
    }
  });

  if (providersQuery.isPending) {
    return <LoadingState label="Loading your profile…" />;
  }
  if (providersQuery.isError) {
    return <Alert tone="error">{getErrorMessage(providersQuery.error)}</Alert>;
  }
  if (!provider) {
    return (
      <EmptyState title="No provider profile">
        Your account is not linked to a provider profile. Ask an administrator to connect it.
      </EmptyState>
    );
  }

  return (
    <main className="container">
      <PageHeader
        title="My schedule"
        description={`${provider.displayName} · manage availability and time off.`}
        actions={
          <Link className="button button-secondary" to={`/providers/${provider.id}`}>
            View public profile
          </Link>
        }
      />

      <div className="detail-layout">
        <div className="stack">
          <section className="card" aria-labelledby="working-hours-heading">
            <h2 id="working-hours-heading">Working hours</h2>
            {scheduleQuery.isPending && <LoadingState label="Loading schedule…" />}
            {scheduleQuery.isError && (
              <Alert tone="error">{getErrorMessage(scheduleQuery.error)}</Alert>
            )}
            <ul className="schedule-list">
              {scheduleQuery.data?.days
                .filter((day) => day.isActive)
                .map((day) => (
                  <li key={day.id}>
                    <strong>{dayNames[day.dayOfWeek] ?? 'Unknown'}</strong>
                    <span>
                      {day.startTime}–{day.endTime}
                    </span>
                    {day.breaks.length > 0 && (
                      <small>
                        {day.breaks
                          .map((entry) => `${entry.startTime}–${entry.endTime}`)
                          .join(', ')}
                      </small>
                    )}
                  </li>
                ))}
            </ul>
          </section>

          <section className="card" aria-labelledby="availability-heading">
            <h2 id="availability-heading">Availability preview</h2>
            <FormField label="Preview date" htmlFor="preview-date">
              <input
                id="preview-date"
                type="date"
                value={previewDate}
                onChange={(event) => setPreviewDate(event.target.value)}
              />
            </FormField>
            {!serviceId && <p>No active service is configured for your profile.</p>}
            {slotsQuery.isPending && serviceId && <LoadingState label="Loading slots…" />}
            {slotsQuery.isError && <Alert tone="error">{getErrorMessage(slotsQuery.error)}</Alert>}
            {slotsQuery.data?.slots.length === 0 && <p>No open slots on this date.</p>}
            <div className="slot-grid">
              {slotsQuery.data?.slots.map((slot) => (
                <span className="slot-button" key={slot.startUtc}>
                  {slot.displayStart}
                </span>
              ))}
            </div>
          </section>
        </div>

        <div className="stack">
          <section className="card" aria-labelledby="time-off-heading">
            <h2 id="time-off-heading">Time off</h2>
            {timeOffQuery.isPending && <LoadingState label="Loading time off…" />}
            {timeOffQuery.isError && (
              <Alert tone="error">{getErrorMessage(timeOffQuery.error)}</Alert>
            )}
            {timeOffQuery.data?.length === 0 && <p>No time off scheduled.</p>}
            <ul className="plain-list">
              {timeOffQuery.data?.map((entry) => (
                <li key={entry.id}>
                  <strong>{formatDateTimeUtc(entry.startUtc)}</strong> –{' '}
                  {formatDateTimeUtc(entry.endUtc)}
                  {entry.reason && <span className="muted"> · {entry.reason}</span>}
                  <button
                    className="link-button link-button-danger"
                    type="button"
                    onClick={() => deleteTimeOff.mutate(entry.id)}
                  >
                    Remove
                  </button>
                </li>
              ))}
            </ul>
            {deleteTimeOff.isError && (
              <Alert tone="error">{getErrorMessage(deleteTimeOff.error)}</Alert>
            )}

            <form
              className="form-stack"
              onSubmit={form.handleSubmit((values) => createTimeOff.mutate(values))}
              noValidate
            >
              <div className="form-grid">
                <FormField
                  label="From"
                  htmlFor="timeoff-start"
                  error={form.formState.errors.startDate?.message}
                >
                  <input id="timeoff-start" type="date" {...form.register('startDate')} />
                </FormField>
                <FormField
                  label="To"
                  htmlFor="timeoff-end"
                  error={form.formState.errors.endDate?.message}
                >
                  <input id="timeoff-end" type="date" {...form.register('endDate')} />
                </FormField>
              </div>
              <FormField
                label="Reason"
                htmlFor="timeoff-reason"
                error={form.formState.errors.reason?.message}
              >
                <input id="timeoff-reason" {...form.register('reason')} />
              </FormField>
              {createTimeOff.isError && (
                <Alert tone="error">{getErrorMessage(createTimeOff.error)}</Alert>
              )}
              {createTimeOff.isSuccess && <Alert tone="success">Time off saved.</Alert>}
              <button
                className="button button-primary"
                type="submit"
                disabled={createTimeOff.isPending}
              >
                Add time off
              </button>
            </form>
          </section>
        </div>
      </div>
    </main>
  );
}
