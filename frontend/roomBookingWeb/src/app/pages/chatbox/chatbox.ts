import { Component, ElementRef, effect, inject, signal, viewChild } from '@angular/core';
import { FormsModule } from '@angular/forms';

import { ChatMessage } from '../../core/chat/chat-message.model';
import { ChatService } from '../../core/chat/chat.service';
import { ChatBubble } from '../../components/chat-bubble/chat-bubble';

const ERROR_REPLY = "Sorry, I couldn't process that. Please try again.";

@Component({
  selector: 'app-chatbox',
  imports: [FormsModule, ChatBubble],
  templateUrl: './chatbox.html',
  styleUrl: './chatbox.scss',
})
export class Chatbox {
  private readonly chatService = inject(ChatService);
  private readonly scrollContainer = viewChild<ElementRef<HTMLDivElement>>('scrollContainer');

  protected readonly messages = signal<ChatMessage[]>([]);
  protected readonly draft = signal('');
  protected readonly waitingForReply = signal(false);

  constructor() {
    effect(() => {
      this.messages();
      this.waitingForReply();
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
    if (!content || this.waitingForReply()) return;

    this.messages.update((list) => [...list, this.buildMessage('User', content)]);
    this.draft.set('');
    this.waitingForReply.set(true);

    this.chatService.sendMessage(content).subscribe({
      next: (response) => {
        this.messages.update((list) => [...list, this.buildMessage('Assistant', response.reply)]);
        this.waitingForReply.set(false);
      },
      error: () => {
        this.messages.update((list) => [...list, this.buildMessage('Assistant', ERROR_REPLY)]);
        this.waitingForReply.set(false);
      },
    });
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
