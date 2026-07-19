import { Injectable, inject } from '@angular/core';
import { HttpClient } from '@angular/common/http';
import { Observable } from 'rxjs';

import { environment } from '../../../environments/environment';
import { SendChatMessageResponse } from './chat-message.model';

@Injectable({ providedIn: 'root' })
export class ChatService {
  private readonly http = inject(HttpClient);

  sendMessage(message: string): Observable<SendChatMessageResponse> {
    return this.http.post<SendChatMessageResponse>(`${environment.apiUrl}/chat`, { message });
  }
}
