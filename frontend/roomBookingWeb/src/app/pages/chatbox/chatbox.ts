import { Component, ElementRef, effect, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { ChatMessage } from '../../core/chat/chat-message.model';
import { ChatBubble } from '../../components/chat-bubble/chat-bubble';

const MOCK_CONVERSATION: ChatMessage[] = [
  {
    id: '1',
    role: 'Assistant',
    content: "Hi! I'm your RoomBooking assistant. How can I help you today?",
    createdAtUtc: '2026-07-18T09:00:00Z',
  },
  {
    id: '2',
    role: 'User',
    content: 'I need a meeting room for 5 people tomorrow at 3pm.',
    createdAtUtc: '2026-07-18T09:00:20Z',
  },
  {
    id: '3',
    role: 'Assistant',
    content: 'Sure! Let me check available rooms for tomorrow at 3:00 PM for 5 people...',
    createdAtUtc: '2026-07-18T09:00:23Z',
  },
  {
    id: '4',
    role: 'Assistant',
    content: "I found Room B - Sapphire available with capacity for 6. Would you like me to book it?",
    createdAtUtc: '2026-07-18T09:00:26Z',
  },
  {
    id: '5',
    role: 'User',
    content: 'Yes, please book it.',
    createdAtUtc: '2026-07-18T09:00:40Z',
  },
  {
    id: '6',
    role: 'Assistant',
    content:
      "Done! Room B - Sapphire is booked for tomorrow from 3:00 PM to 4:00 PM. You'll get a confirmation shortly.",
    createdAtUtc: '2026-07-18T09:00:43Z',
  },
];

const MOCK_REPLY = "Got it, I'll take care of that for you.";

@Component({
  selector: 'app-chatbox',
  imports: [FormsModule, ChatBubble],
  templateUrl: './chatbox.html',
  styleUrl: './chatbox.scss',
})
export class Chatbox {
  private readonly scrollContainer = viewChild<ElementRef<HTMLDivElement>>('scrollContainer');

  protected readonly messages = signal<ChatMessage[]>(MOCK_CONVERSATION);
  protected readonly draft = signal('');
  protected readonly assistantTyping = signal(false);

  constructor() {
    effect(() => {
      this.messages();
      this.assistantTyping();
      const el = this.scrollContainer()?.nativeElement;
      if (el) {
        queueMicrotask(() => {
          el.scrollTop = el.scrollHeight;
        });
      }
    });
  }

  protected sendMessage(): void {
    const content = this.draft().trim();
    if (!content) return;

    this.messages.update((list) => [...list, this.buildMessage('User', content)]);
    this.draft.set('');

    this.assistantTyping.set(true);
    setTimeout(() => {
      this.messages.update((list) => [...list, this.buildMessage('Assistant', MOCK_REPLY)]);
      this.assistantTyping.set(false);
    }, 900);
  }

  private buildMessage(role: ChatMessage['role'], content: string): ChatMessage {
    return {
      id: crypto.randomUUID(),
      role,
      content,
      createdAtUtc: new Date().toISOString(),
    };
  }
}
