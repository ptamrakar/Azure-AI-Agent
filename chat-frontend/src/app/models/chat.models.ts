export interface ChatMessage {
  role: 'user' | 'assistant';
  content: string;
  timestamp: Date;
}

export interface ChatRequest {
  message: string;
  conversationId: string | null;
}

export interface ChatResponse {
  reply: string;
  conversationId: string;
  success: boolean;
  error?: string;
}
