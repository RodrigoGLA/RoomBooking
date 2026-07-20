export type AppointmentStatus = 'Confirmed' | 'Cancelled';

export interface Appointment {
  id: string;
  roomId: string;
  start: string;
  end: string;
  title: string;
  attendeeCount: number;
  status: AppointmentStatus;
}
