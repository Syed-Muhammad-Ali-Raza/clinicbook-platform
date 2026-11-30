import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useCallback, useState } from 'react';
import { useForm } from 'react-hook-form';
import { z } from 'zod';

import { Alert, EmptyState, LoadingState, PageHeader, Pagination } from '../../components/ui';
import { notificationsApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { useAuth } from '../../lib/api/useAuth';
import { formatDateTimeUtc } from '../../lib/format';
import { useSignalRNotifications } from '../../lib/realtime/useSignalRNotifications';
import { queryKeys } from '../../lib/queryClient';
import type { PagedResult, RealtimeNotification } from '../../lib/api/types';

const preferencesSchema = z.object({
  emailEnabled: z.boolean(),
  smsEnabled: z.boolean(),
  inAppEnabled: z.boolean(),
  reminder24hEnabled: z.boolean(),
  reminder2hEnabled: z.boolean()
});

type PreferencesValues = z.infer<typeof preferencesSchema>;

export function NotificationsPage() {
  const { status } = useAuth();
  const queryClient = useQueryClient();
  const [page, setPage] = useState(1);
  const [liveMessage, setLiveMessage] = useState<string | undefined>();

  const notificationsQuery = useQuery({
    queryKey: [...queryKeys.notifications, page],
    queryFn: () => notificationsApi.list(page, 20)
  });
  const preferencesQuery = useQuery({
    queryKey: queryKeys.preferences,
    queryFn: () => notificationsApi.getPreferences()
  });

  const onNotification = useCallback(
    (notification: RealtimeNotification) => {
      setLiveMessage(`${notification.title}: ${notification.message}`);
      queryClient.setQueryData<PagedResult<NotificationsQueryItem>>(
        [...queryKeys.notifications, 1],
        (current) =>
          current
            ? {
                ...current,
                items: [
                  {
                    id: notification.id,
                    userId: notification.userId,
                    channel: 'InApp',
                    title: notification.title,
                    message: notification.message,
                    status: 'Pending',
                    createdAtUtc: notification.createdAtUtc,
                    sentAtUtc: null,
                    readAtUtc: null,
                    relatedEntityType: notification.relatedEntityType ?? null,
                    relatedEntityId: notification.relatedEntityId ?? null
                  },
                  ...current.items
                ]
              }
            : undefined
      );
      void queryClient.invalidateQueries({ queryKey: queryKeys.notifications });
    },
    [queryClient]
  );

  useSignalRNotifications(status === 'authenticated', onNotification);

  const markRead = useMutation({
    mutationFn: (id: string) => notificationsApi.markRead(id),
    onSuccess: () => {
      void queryClient.invalidateQueries({ queryKey: queryKeys.notifications });
    }
  });
  const updatePreferences = useMutation({
    mutationFn: (values: PreferencesValues) => notificationsApi.updatePreferences(values),
    onSuccess: (preferences) => {
      queryClient.setQueryData(queryKeys.preferences, preferences);
    }
  });

  const form = useForm<PreferencesValues>({
    resolver: zodResolver(preferencesSchema),
    defaultValues: {
      emailEnabled: true,
      smsEnabled: false,
      inAppEnabled: true,
      reminder24hEnabled: true,
      reminder2hEnabled: true
    },
    values: preferencesQuery.data
  });

  return (
    <main className="container">
      <PageHeader title="Notifications" description="Recent alerts and delivery preferences." />

      {liveMessage && (
        <div className="alert alert-success" role="status" aria-live="polite">
          <strong>New alert:</strong> {liveMessage}
        </div>
      )}

      <section className="card" aria-labelledby="alerts-heading">
        <h2 id="alerts-heading">Recent alerts</h2>
        {notificationsQuery.isPending && <LoadingState label="Loading alerts…" />}
        {notificationsQuery.isError && (
          <Alert tone="error">{getErrorMessage(notificationsQuery.error)}</Alert>
        )}
        {notificationsQuery.data?.items.length === 0 && (
          <EmptyState title="No alerts yet">Appointment reminders will appear here.</EmptyState>
        )}
        <ul className="notification-list">
          {notificationsQuery.data?.items.map((notification) => (
            <li key={notification.id} className={notification.readAtUtc ? 'is-read' : ''}>
              <div>
                <strong>{notification.title}</strong>
                <p>{notification.message}</p>
                <small>{formatDateTimeUtc(notification.createdAtUtc)}</small>
              </div>
              {!notification.readAtUtc && (
                <button
                  className="button button-ghost"
                  type="button"
                  onClick={() => markRead.mutate(notification.id)}
                >
                  Mark read
                </button>
              )}
            </li>
          ))}
        </ul>
        {notificationsQuery.data && (
          <Pagination
            page={page}
            pageSize={20}
            totalCount={notificationsQuery.data.totalCount}
            onPageChange={setPage}
          />
        )}
      </section>

      <section className="card" aria-labelledby="preferences-heading">
        <h2 id="preferences-heading">Delivery preferences</h2>
        {preferencesQuery.isPending && <LoadingState label="Loading preferences…" />}
        {preferencesQuery.isError && (
          <Alert tone="error">{getErrorMessage(preferencesQuery.error)}</Alert>
        )}
        <form
          className="form-stack preference-list"
          onSubmit={form.handleSubmit((values) => updatePreferences.mutate(values))}
        >
          {(
            [
              ['emailEnabled', 'Email notifications'],
              ['smsEnabled', 'SMS notifications'],
              ['inAppEnabled', 'In-app notifications'],
              ['reminder24hEnabled', '24-hour reminder'],
              ['reminder2hEnabled', '2-hour reminder']
            ] as const
          ).map(([field, label]) => (
            <label className="checkbox-field" key={field} htmlFor={`preference-${field}`}>
              <input id={`preference-${field}`} type="checkbox" {...form.register(field)} />
              {label}
            </label>
          ))}
          {updatePreferences.isError && (
            <Alert tone="error">{getErrorMessage(updatePreferences.error)}</Alert>
          )}
          {updatePreferences.isSuccess && <Alert tone="success">Preferences saved.</Alert>}
          <button
            className="button button-primary"
            type="submit"
            disabled={updatePreferences.isPending}
          >
            Save preferences
          </button>
        </form>
      </section>
    </main>
  );
}

type NotificationsQueryItem = {
  id: string;
  userId: string;
  channel: string;
  title: string;
  message: string;
  status: string;
  createdAtUtc: string;
  sentAtUtc: string | null;
  readAtUtc: string | null;
  relatedEntityType: string | null;
  relatedEntityId: string | null;
};
