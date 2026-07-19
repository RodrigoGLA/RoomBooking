import { Component, computed, inject, signal } from '@angular/core';

import { Appointment } from '../../core/appointments/appointment.model';
import { AppointmentsService } from '../../core/appointments/appointments.service';
import { BookingItem } from '../../components/booking-item/booking-item';
import { ConfirmDialog } from '../../components/confirm-dialog/confirm-dialog';

@Component({
  selector: 'app-my-bookings',
  imports: [BookingItem, ConfirmDialog],
  templateUrl: './my-bookings.html',
  styleUrl: './my-bookings.scss',
})
export class MyBookings {
  private readonly appointmentsService = inject(AppointmentsService);

  protected readonly bookings = signal<Appointment[]>([]);
  protected readonly loading = signal(true);
  protected readonly errorMessage = signal<string | null>(null);
  protected readonly pendingDelete = signal<Appointment | null>(null);
  protected readonly deleting = signal(false);

  protected readonly pendingDeleteMessage = computed(() => {
    const booking = this.pendingDelete();
    if (!booking) return '';
    return `This will cancel "${booking.title}" in Room ${booking.roomId}. This can't be undone.`;
  });

  constructor() {
    this.load();
  }

  private load(): void {
    this.loading.set(true);
    this.appointmentsService.getMine().subscribe({
      next: (bookings) => {
        this.bookings.set(bookings);
        this.loading.set(false);
      },
      error: () => {
        this.errorMessage.set('Could not load your bookings. Please try again.');
        this.loading.set(false);
      },
    });
  }

  protected onDeleteRequested(id: string): void {
    this.pendingDelete.set(this.bookings().find((b) => b.id === id) ?? null);
  }

  protected onCancelDelete(): void {
    this.pendingDelete.set(null);
  }

  protected onConfirmDelete(): void {
    const booking = this.pendingDelete();
    if (!booking) return;

    this.deleting.set(true);
    this.appointmentsService.cancel(booking.id).subscribe({
      next: () => {
        this.bookings.update((list) => list.filter((b) => b.id !== booking.id));
        this.deleting.set(false);
        this.pendingDelete.set(null);
      },
      error: () => {
        this.errorMessage.set('Could not cancel the booking. Please try again.');
        this.deleting.set(false);
        this.pendingDelete.set(null);
      },
    });
  }
}
