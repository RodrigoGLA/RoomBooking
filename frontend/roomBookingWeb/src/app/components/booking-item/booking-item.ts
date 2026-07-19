import { Component, input, output } from '@angular/core';
import { DatePipe } from '@angular/common';

import { Appointment } from '../../core/appointments/appointment.model';

@Component({
  selector: 'app-booking-item',
  imports: [DatePipe],
  templateUrl: './booking-item.html',
  styleUrl: './booking-item.scss',
})
export class BookingItem {
  readonly appointment = input.required<Appointment>();
  readonly deleteRequested = output<string>();

  protected onDeleteClick(): void {
    this.deleteRequested.emit(this.appointment().id);
  }
}
