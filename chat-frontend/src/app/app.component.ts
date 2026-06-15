import { Component } from '@angular/core';
import { ChatWidgetComponent } from './chat-widget/chat-widget.component';

@Component({
  selector: 'app-root',
  standalone: true,
  imports: [ChatWidgetComponent],
  template: `
    <main class="page">
      <h1>My Angular App</h1>
      <p>Your application content goes here.</p>
    </main>
    <app-chat-widget />
  `,
  styles: [`
    .page {
      padding: 48px 40px;
      font-family: system-ui, -apple-system, sans-serif;

      h1 {
        font-size: 2rem;
        font-weight: 700;
        color: #1e293b;
        margin-bottom: 8px;
      }

      p {
        color: #64748b;
        font-size: 1rem;
      }
    }
  `]
})
export class AppComponent {}
