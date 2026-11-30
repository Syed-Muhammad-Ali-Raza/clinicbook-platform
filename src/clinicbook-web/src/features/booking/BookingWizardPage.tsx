import { useMutation, useQuery } from '@tanstack/react-query';
import { useEffect, useState, type FormEvent } from 'react';
import { Link, useParams, useSearchParams } from 'react-router-dom';

import { FormField } from '../../components/FormField';
import { Alert, LoadingState, PageHeader } from '../../components/ui';
import { appointmentsApi, catalogApi, paymentsApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { formatMoney, formatTimeUtc, todayIsoDate } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';

export function BookingWizardPage() {
  const { providerId = '' } = useParams();
  const [searchParams] = useSearchParams();
  const initialStart = searchParams.get('startUtc') ?? '';
  const [serviceId, setServiceId] = useState(searchParams.get('serviceId') ?? '');
  const [date, setDate] = useState(initialStart ? initialStart.slice(0, 10) : todayIsoDate());
  const [startUtc, setStartUtc] = useState(initialStart);

  const providerQuery = useQuery({
    queryKey: queryKeys.provider(providerId),
    queryFn: () => catalogApi.getProvider(providerId),
    enabled: Boolean(providerId)
  });

  const slotsQuery = useQuery({
    queryKey: queryKeys.slots(providerId, date, serviceId),
    queryFn: () => catalogApi.getSlots(providerId, date, serviceId),
    enabled: Boolean(providerId && date && serviceId)
  });

  const checkout = useMutation({
    mutationFn: async () => {
      const appointment = await appointmentsApi.hold({
        providerId,
        serviceId,
        startUtc
      });
      return paymentsApi.checkout(appointment.id);
    }
  });

  useEffect(() => {
    if (checkout.isSuccess && checkout.data && import.meta.env.MODE !== 'test') {
      window.location.assign(checkout.data.checkoutUrl);
    }
  }, [checkout.isSuccess, checkout.data]);

  const onSubmit = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    if (!serviceId || !startUtc) {
      return;
    }
    checkout.mutate();
  };

  return (
    <main className="container">
      <PageHeader
        title="Complete your booking"
        description="Select an available slot, then continue to secure payment."
      />

      {providerQuery.isPending && <LoadingState label="Loading provider…" />}
      {providerQuery.isError && <Alert tone="error">{getErrorMessage(providerQuery.error)}</Alert>}

      {providerQuery.data && (
        <form className="card form-stack" onSubmit={onSubmit}>
          <div className="booking-summary">
            <h2>{providerQuery.data.displayName}</h2>
            <p className="muted">Your appointment is held for 10 minutes while you pay.</p>
          </div>

          <div className="form-grid">
            <FormField label="Service" htmlFor="booking-service">
              <select
                id="booking-service"
                value={serviceId}
                onChange={(event) => {
                  setServiceId(event.target.value);
                  setStartUtc('');
                }}
              >
                <option value="">Select a service</option>
                {providerQuery.data.services
                  .filter((service) => service.isActive)
                  .map((service) => (
                    <option key={service.id} value={service.id}>
                      {service.name} · {service.durationMinutes} min ·{' '}
                      {formatMoney(service.priceMinor, service.currencyCode)}
                    </option>
                  ))}
              </select>
            </FormField>
            <FormField label="Date" htmlFor="booking-date">
              <input
                id="booking-date"
                type="date"
                value={date}
                onChange={(event) => {
                  setDate(event.target.value);
                  setStartUtc('');
                }}
              />
            </FormField>
          </div>

          {slotsQuery.isPending && serviceId && <LoadingState label="Loading availability…" />}
          {slotsQuery.isError && <Alert tone="error">{getErrorMessage(slotsQuery.error)}</Alert>}
          {slotsQuery.data?.slots.length === 0 && (
            <Alert tone="info">No slots are available on this date. Choose another date.</Alert>
          )}
          {slotsQuery.data && slotsQuery.data.slots.length > 0 && (
            <fieldset className="slot-fieldset">
              <legend>Available times</legend>
              <div className="slot-grid">
                {slotsQuery.data.slots.map((slot) => (
                  <label className="slot-choice" key={slot.startUtc}>
                    <input
                      type="radio"
                      name="startUtc"
                      value={slot.startUtc}
                      checked={startUtc === slot.startUtc}
                      onChange={() => setStartUtc(slot.startUtc)}
                    />
                    <span>
                      {slot.displayStart} <small>({formatTimeUtc(slot.startUtc)})</small>
                    </span>
                  </label>
                ))}
              </div>
            </fieldset>
          )}

          {checkout.isError && (
            <Alert tone="error" title="Booking could not be started">
              {getErrorMessage(checkout.error)}
            </Alert>
          )}
          {checkout.isSuccess && checkout.data && (
            <Alert tone="success" title="Redirecting to secure payment…">
              <a href={checkout.data.checkoutUrl}>Continue to payment manually</a>
            </Alert>
          )}

          <div className="form-actions">
            <Link className="button button-ghost" to={`/providers/${providerId}`}>
              Back
            </Link>
            <button
              className="button button-primary"
              type="submit"
              disabled={!serviceId || !startUtc || checkout.isPending || checkout.isSuccess}
            >
              {checkout.isPending ? 'Preparing payment…' : 'Continue to payment'}
            </button>
          </div>
        </form>
      )}
    </main>
  );
}
