import { useQuery } from '@tanstack/react-query';
import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';

import { FormField } from '../../components/FormField';
import { Alert, EmptyState, LoadingState, PageHeader } from '../../components/ui';
import { catalogApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { formatMoney, formatTimeUtc, todayIsoDate } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';

const dayNames = ['Sunday', 'Monday', 'Tuesday', 'Wednesday', 'Thursday', 'Friday', 'Saturday'];

export function ProviderDetailPage() {
  const { id = '' } = useParams();
  const [serviceId, setServiceId] = useState('');
  const [date, setDate] = useState(todayIsoDate());
  const [timeZone, setTimeZone] = useState(
    () => Intl.DateTimeFormat().resolvedOptions().timeZone || 'UTC'
  );

  const providerQuery = useQuery({
    queryKey: queryKeys.provider(id),
    queryFn: () => catalogApi.getProvider(id),
    enabled: Boolean(id)
  });

  useEffect(() => {
    const active = providerQuery.data?.services.find((service) => service.isActive);
    if (active && !serviceId) {
      setServiceId(active.id);
    }
  }, [providerQuery.data, serviceId]);

  const scheduleQuery = useQuery({
    queryKey: queryKeys.schedule(id),
    queryFn: () => catalogApi.getSchedule(id),
    enabled: Boolean(id)
  });

  const slotsQuery = useQuery({
    queryKey: queryKeys.slots(id, date, serviceId),
    queryFn: () => catalogApi.getSlots(id, date, serviceId, timeZone),
    enabled: Boolean(id && date && serviceId)
  });

  if (providerQuery.isPending) {
    return <LoadingState label="Loading provider…" />;
  }
  if (providerQuery.isError) {
    return <Alert tone="error">{getErrorMessage(providerQuery.error)}</Alert>;
  }

  const provider = providerQuery.data;
  if (!provider) {
    return <EmptyState title="Provider unavailable">This provider could not be found.</EmptyState>;
  }

  return (
    <main className="container">
      <PageHeader
        title={provider.displayName}
        description={provider.bio ?? 'Review availability and choose an appointment time.'}
      />

      <div className="detail-layout">
        <section className="card" aria-labelledby="booking-options-heading">
          <h2 id="booking-options-heading">Choose a time</h2>
          <div className="form-grid">
            <FormField label="Service" htmlFor="detail-service">
              <select
                id="detail-service"
                value={serviceId}
                onChange={(e) => setServiceId(e.target.value)}
              >
                <option value="">Select a service</option>
                {provider.services
                  .filter((service) => service.isActive)
                  .map((service) => (
                    <option key={service.id} value={service.id}>
                      {service.name} · {service.durationMinutes} min ·{' '}
                      {formatMoney(service.priceMinor, service.currencyCode)}
                    </option>
                  ))}
              </select>
            </FormField>
            <FormField label="Date" htmlFor="detail-date">
              <input
                id="detail-date"
                type="date"
                value={date}
                onChange={(e) => setDate(e.target.value)}
              />
            </FormField>
            <FormField
              label="Display time zone"
              htmlFor="detail-timezone"
              hint="IANA names such as Europe/London."
            >
              <input
                id="detail-timezone"
                value={timeZone}
                onChange={(e) => setTimeZone(e.target.value)}
              />
            </FormField>
          </div>

          {!serviceId && (
            <EmptyState title="Select a service">
              Choose a service to see available slots.
            </EmptyState>
          )}
          {slotsQuery.isPending && serviceId && <LoadingState label="Loading availability…" />}
          {slotsQuery.isError && <Alert tone="error">{getErrorMessage(slotsQuery.error)}</Alert>}
          {slotsQuery.data?.slots.length === 0 && (
            <EmptyState title="No slots on this date">Try another date or service.</EmptyState>
          )}
          {slotsQuery.data && slotsQuery.data.slots.length > 0 && (
            <div className="slot-grid">
              {slotsQuery.data.slots.map((slot) => (
                <Link
                  className="slot-button"
                  key={slot.startUtc}
                  to={`/booking/${provider.id}?serviceId=${serviceId}&startUtc=${encodeURIComponent(slot.startUtc)}`}
                >
                  <span>{slot.displayStart}</span>
                  <small>{formatTimeUtc(slot.startUtc)}</small>
                </Link>
              ))}
            </div>
          )}
        </section>

        <aside className="card" aria-labelledby="schedule-heading">
          <h2 id="schedule-heading">Weekly schedule</h2>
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
                  {day.breaks.length > 0 && <small>{day.breaks.length} break(s)</small>}
                </li>
              ))}
          </ul>
        </aside>
      </div>
    </main>
  );
}
