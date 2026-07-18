import { Component, input } from '@angular/core';
import { DatePipe } from '@angular/common';

import { ChatMessage } from '../../core/chat/chat-message.model';

@Component({
  selector: 'app-chat-bubble',
  imports: [DatePipe],
  host: {
    class: 'message',
    '[class.message--user]': "message().role === 'User'",
  },
  templateUrl: './chat-bubble.html',
  styleUrl: './chat-bubble.scss',
})
export class ChatBubble {
  readonly message = input.required<ChatMessage>();
}
