import { z } from 'zod';

export const cancelSchema = z.object({
  reason: z.string().trim().min(3, 'Tell us why you are cancelling.').max(500)
});

export type CancelValues = z.infer<typeof cancelSchema>;

export const rescheduleSchema = z.object({
  startUtc: z.string().min(1, 'Choose a new appointment time.')
});

export type RescheduleValues = z.infer<typeof rescheduleSchema>;

export const noteSchema = z.object({
  title: z.string().trim().min(2, 'Title is required.').max(200),
  content: z.string().trim().min(2, 'Note content is required.').max(10_000)
});

export type NoteValues = z.infer<typeof noteSchema>;
