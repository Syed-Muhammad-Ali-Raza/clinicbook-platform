import { zodResolver } from '@hookform/resolvers/zod';
import { useMutation, useQuery, useQueryClient } from '@tanstack/react-query';
import { useState, type FormEvent } from 'react';
import { useForm } from 'react-hook-form';
import { Link, useParams } from 'react-router-dom';

import { FormField } from '../../components/FormField';
import { Alert, LoadingState, PageHeader, StatusBadge } from '../../components/ui';
import { appointmentsApi, catalogApi, recordsApi } from '../../lib/api/api';
import { getErrorMessage } from '../../lib/api/apiClient';
import { useAuth } from '../../lib/api/useAuth';
import { formatDateTimeUtc, formatMoney, todayIsoDate } from '../../lib/format';
import { queryKeys } from '../../lib/queryClient';
import {
  cancelSchema,
  noteSchema,
  rescheduleSchema,
  type CancelValues,
  type NoteValues,
  type RescheduleValues
} from './schemas';

const recordWriteRoles = ['Doctor', 'ClinicManager', 'Admin'];

export function AppointmentDetailPage() {
  const { id = '' } = useParams();
  const queryClient = useQueryClient();
  const { hasRole } = useAuth();
  const canWriteRecords = hasRole(...recordWriteRoles);
  const [rescheduleDate, setRescheduleDate] = useState(todayIsoDate());

  const appointmentQuery = useQuery({
    queryKey: queryKeys.appointment(id),
    queryFn: () => appointmentsApi.getById(id),
    enabled: Boolean(id)
  });
  const appointment = appointmentQuery.data;

  const notesQuery = useQuery({
    queryKey: queryKeys.notes(id),
    queryFn: () => recordsApi.listNotes(id),
    enabled: Boolean(id)
  });
  const attachmentsQuery = useQuery({
    queryKey: queryKeys.attachments(id),
    queryFn: () => recordsApi.listAttachments(id),
    enabled: Boolean(id)
  });
  const slotsQuery = useQuery({
    queryKey: queryKeys.slots(
      appointment?.providerId ?? '',
      rescheduleDate,
      appointment?.serviceId ?? ''
    ),
    queryFn: () =>
      catalogApi.getSlots(
        appointment?.providerId ?? '',
        rescheduleDate,
        appointment?.serviceId ?? ''
      ),
    enabled: Boolean(appointment && appointment.status === 'Held')
  });

  const invalidate = () => {
    void queryClient.invalidateQueries({ queryKey: queryKeys.appointment(id) });
    void queryClient.invalidateQueries({ queryKey: queryKeys.appointments });
    void queryClient.invalidateQueries({ queryKey: queryKeys.notes(id) });
    void queryClient.invalidateQueries({ queryKey: queryKeys.attachments(id) });
  };

  const cancel = useMutation({
    mutationFn: (reason: string) => appointmentsApi.cancel(id, reason),
    onSuccess: invalidate
  });
  const reschedule = useMutation({
    mutationFn: (startUtc: string) => appointmentsApi.reschedule(id, startUtc),
    onSuccess: invalidate
  });
  const addNote = useMutation({
    mutationFn: (values: NoteValues) => recordsApi.createNote(id, values.title, values.content),
    onSuccess: invalidate
  });
  const upload = useMutation({
    mutationFn: (file: File) => recordsApi.uploadAttachment(id, file),
    onSuccess: invalidate
  });

  const cancelForm = useForm<CancelValues>({
    resolver: zodResolver(cancelSchema),
    defaultValues: { reason: '' }
  });
  const rescheduleForm = useForm<RescheduleValues>({
    resolver: zodResolver(rescheduleSchema),
    defaultValues: { startUtc: '' }
  });
  const noteForm = useForm<NoteValues>({
    resolver: zodResolver(noteSchema),
    defaultValues: { title: '', content: '' }
  });

  const onCancel = cancelForm.handleSubmit((values) => cancel.mutate(values.reason));
  const onReschedule = rescheduleForm.handleSubmit((values) => reschedule.mutate(values.startUtc));
  const onAddNote = noteForm.handleSubmit((values) => {
    addNote.mutate(values);
    noteForm.reset();
  });
  const onUpload = (event: FormEvent<HTMLFormElement>) => {
    event.preventDefault();
    const input = event.currentTarget.elements.namedItem('attachment') as HTMLInputElement | null;
    const file = input?.files?.[0];
    if (file) {
      upload.mutate(file);
    }
  };

  const openDownload = async (attachmentId: string) => {
    try {
      const url = await recordsApi.getDownloadUrl(id, attachmentId);
      window.open(url, '_blank', 'noopener,noreferrer');
    } catch {
      // The list view surfaces authorization errors; avoid leaking signed URL details here.
    }
  };

  if (appointmentQuery.isPending) {
    return <LoadingState label="Loading appointment…" />;
  }
  if (appointmentQuery.isError || !appointment) {
    return <Alert tone="error">{getErrorMessage(appointmentQuery.error)}</Alert>;
  }

  const canCancel = appointment.status === 'Confirmed' || appointment.status === 'Held';
  const canReschedule = appointment.status === 'Held';

  return (
    <main className="container">
      <PageHeader
        title="Appointment details"
        description={`Reference ${appointment.id.slice(0, 8)}`}
        actions={
          <Link className="button button-ghost" to="/appointments">
            Back to appointments
          </Link>
        }
      />

      <section className="card detail-summary" aria-labelledby="appointment-summary-heading">
        <h2 id="appointment-summary-heading">Summary</h2>
        <dl className="definition-list">
          <div>
            <dt>When</dt>
            <dd>{formatDateTimeUtc(appointment.startUtc)}</dd>
          </div>
          <div>
            <dt>Status</dt>
            <dd>
              <StatusBadge status={appointment.status} />
            </dd>
          </div>
          <div>
            <dt>Provider</dt>
            <dd>{appointment.providerId.slice(0, 8)}…</dd>
          </div>
          <div>
            <dt>Price</dt>
            <dd>{formatMoney(appointment.priceMinor, appointment.currencyCode)}</dd>
          </div>
          <div>
            <dt>Reschedules</dt>
            <dd>{appointment.rescheduleCount}</dd>
          </div>
        </dl>
        {appointment.cancellationReason && (
          <Alert tone="info" title="Cancellation reason">
            {appointment.cancellationReason}
          </Alert>
        )}
      </section>

      <div className="detail-layout">
        <div className="stack">
          {canCancel && (
            <section className="card" aria-labelledby="cancel-heading">
              <h2 id="cancel-heading">Cancel appointment</h2>
              {cancel.isSuccess ? (
                <Alert tone="success">Appointment cancelled.</Alert>
              ) : (
                <form className="form-stack" onSubmit={onCancel} noValidate>
                  <FormField
                    label="Reason"
                    htmlFor="cancel-reason"
                    error={cancelForm.formState.errors.reason?.message}
                  >
                    <input id="cancel-reason" {...cancelForm.register('reason')} />
                  </FormField>
                  {cancel.isError && <Alert tone="error">{getErrorMessage(cancel.error)}</Alert>}
                  <button
                    className="button button-danger"
                    type="submit"
                    disabled={cancel.isPending}
                  >
                    Cancel appointment
                  </button>
                </form>
              )}
            </section>
          )}

          {canReschedule && (
            <section className="card" aria-labelledby="reschedule-heading">
              <h2 id="reschedule-heading">Reschedule</h2>
              <form className="form-stack" onSubmit={onReschedule} noValidate>
                <FormField label="New date" htmlFor="reschedule-date">
                  <input
                    id="reschedule-date"
                    type="date"
                    value={rescheduleDate}
                    onChange={(event) => setRescheduleDate(event.target.value)}
                  />
                </FormField>
                {slotsQuery.data?.slots.length === 0 && <p>No slots available on this date.</p>}
                <fieldset className="slot-fieldset">
                  <legend>Available times</legend>
                  <div className="slot-grid">
                    {slotsQuery.data?.slots.map((slot) => (
                      <label className="slot-choice" key={slot.startUtc}>
                        <input
                          type="radio"
                          value={slot.startUtc}
                          {...rescheduleForm.register('startUtc')}
                        />
                        <span>{slot.displayStart}</span>
                      </label>
                    ))}
                  </div>
                </fieldset>
                {rescheduleForm.formState.errors.startUtc && (
                  <Alert tone="error">Choose an available time.</Alert>
                )}
                {reschedule.isError && (
                  <Alert tone="error">{getErrorMessage(reschedule.error)}</Alert>
                )}
                <button
                  className="button button-secondary"
                  type="submit"
                  disabled={reschedule.isPending}
                >
                  Save new time
                </button>
              </form>
            </section>
          )}
        </div>

        <div className="stack">
          <section className="card" aria-labelledby="notes-heading">
            <h2 id="notes-heading">Clinical notes</h2>
            {notesQuery.isPending && <LoadingState label="Loading notes…" />}
            {notesQuery.isError && <Alert tone="error">{getErrorMessage(notesQuery.error)}</Alert>}
            {notesQuery.data?.items.length === 0 && <p>No notes recorded.</p>}
            <ul className="note-list">
              {notesQuery.data?.items.map((note) => (
                <li key={note.id}>
                  <strong>{note.title}</strong>
                  <p>{note.content}</p>
                  <small>{formatDateTimeUtc(note.createdAtUtc)}</small>
                </li>
              ))}
            </ul>
            {canWriteRecords && (
              <form className="form-stack" onSubmit={onAddNote} noValidate>
                <FormField
                  label="Title"
                  htmlFor="note-title"
                  error={noteForm.formState.errors.title?.message}
                >
                  <input id="note-title" {...noteForm.register('title')} />
                </FormField>
                <FormField
                  label="Note"
                  htmlFor="note-content"
                  error={noteForm.formState.errors.content?.message}
                >
                  <textarea id="note-content" rows={4} {...noteForm.register('content')} />
                </FormField>
                {addNote.isError && <Alert tone="error">{getErrorMessage(addNote.error)}</Alert>}
                <button
                  className="button button-secondary"
                  type="submit"
                  disabled={addNote.isPending}
                >
                  Add note
                </button>
              </form>
            )}
          </section>

          <section className="card" aria-labelledby="attachments-heading">
            <h2 id="attachments-heading">Attachments</h2>
            {attachmentsQuery.isPending && <LoadingState label="Loading attachments…" />}
            {attachmentsQuery.isError && (
              <Alert tone="error">{getErrorMessage(attachmentsQuery.error)}</Alert>
            )}
            {attachmentsQuery.data?.items.length === 0 && <p>No attachments uploaded.</p>}
            <ul className="plain-list">
              {attachmentsQuery.data?.items.map((attachment) => (
                <li key={attachment.id}>
                  <button
                    className="link-button"
                    type="button"
                    onClick={() => void openDownload(attachment.id)}
                  >
                    {attachment.fileName}
                  </button>{' '}
                  <small>{formatMoney(Math.round(attachment.sizeBytes / 1000), 'USD')} KB</small>
                </li>
              ))}
            </ul>
            {canWriteRecords && (
              <form className="form-stack" onSubmit={onUpload}>
                <FormField
                  label="Upload file"
                  htmlFor="attachment-file"
                  hint="PDF, PNG, JPG, or DOCX up to 10 MB."
                >
                  <input
                    id="attachment-file"
                    name="attachment"
                    type="file"
                    accept=".pdf,.png,.jpg,.jpeg,.docx"
                  />
                </FormField>
                {upload.isError && <Alert tone="error">{getErrorMessage(upload.error)}</Alert>}
                <button
                  className="button button-secondary"
                  type="submit"
                  disabled={upload.isPending}
                >
                  Upload
                </button>
              </form>
            )}
          </section>
        </div>
      </div>
    </main>
  );
}
