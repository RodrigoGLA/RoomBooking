import { ComponentFixture, TestBed } from '@angular/core/testing';

import { BookingItem } from './booking-item';
import { Appointment } from '../../core/appointments/appointment.model';

describe('BookingItem', () => {
  let component: BookingItem;
  let fixture: ComponentFixture<BookingItem>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [BookingItem],
    }).compileComponents();

    fixture = TestBed.createComponent(BookingItem);
    const appointment: Appointment = {
      id: '1',
      roomId: 'A',
      start: '2026-07-20T15:00:00Z',
      end: '2026-07-20T16:00:00Z',
      title: 'Weekly sync',
      attendeeCount: 4,
      status: 'Confirmed',
    };
    fixture.componentRef.setInput('appointment', appointment);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
