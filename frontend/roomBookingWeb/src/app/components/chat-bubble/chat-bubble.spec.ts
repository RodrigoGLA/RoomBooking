import { ComponentFixture, TestBed } from '@angular/core/testing';

import { ChatBubble } from './chat-bubble';
import { ChatMessage } from '../../core/chat/chat-message.model';

describe('ChatBubble', () => {
  let component: ChatBubble;
  let fixture: ComponentFixture<ChatBubble>;

  beforeEach(async () => {
    await TestBed.configureTestingModule({
      imports: [ChatBubble],
    }).compileComponents();

    fixture = TestBed.createComponent(ChatBubble);
    const message: ChatMessage = {
      id: '1',
      role: 'User',
      content: 'Hello',
      createdAtUtc: new Date().toISOString(),
    };
    fixture.componentRef.setInput('message', message);
    component = fixture.componentInstance;
    await fixture.whenStable();
  });

  it('should create', () => {
    expect(component).toBeTruthy();
  });
});
