import React from "react";
import axios from "axios";
import { useQueryClient } from "@tanstack/react-query";
import { CHAT_URL } from "../constants/api";
import { buildCachedChatContext, extractChatError } from "../utils/chat";
import { formatChatTimestamp } from "../utils/format";

export default function AiChatWidget() {
  const queryClient = useQueryClient();
  const [isOpen, setIsOpen] = React.useState(false);
  const [messages, setMessages] = React.useState(() => [
    {
      id: "assistant-welcome-widget",
      role: "assistant",
      content:
        "Hej! Jeg er BoligMatch AI. Skriv her, så foreslår jeg næste skridt.",
      timestamp: new Date().toISOString(),
    },
  ]);
  const [userMessage, setUserMessage] = React.useState("");
  const [isSending, setIsSending] = React.useState(false);
  const [statusMessage, setStatusMessage] = React.useState("");
  const historyRef = React.useRef(null);
  const inputRef = React.useRef(null);
  const panelId = React.useId();
  const inputId = React.useId();

  React.useEffect(() => {
    if (!isOpen) return;

    if (historyRef.current) {
      historyRef.current.scrollTo({
        top: historyRef.current.scrollHeight,
        behavior: "smooth",
      });
    }

    if (inputRef.current) {
      inputRef.current.focus();
    }
  }, [isOpen, messages]);

  const sendMessage = async () => {
    const trimmed = userMessage.trim();
    if (!trimmed || isSending) {
      return;
    }

    const userEntry = {
      id: `user-${Date.now()}`,
      role: "user",
      content: trimmed,
      timestamp: new Date().toISOString(),
    };

    setMessages((prev) => [...prev, userEntry]);
    setUserMessage("");
    setStatusMessage("");
    setIsSending(true);

    try {
      const cachedContext = await buildCachedChatContext(queryClient);
      const outboundMessage = cachedContext
        ? `Kontekst:\n${cachedContext}\n\nBrugerbesked:\n${trimmed}`
        : trimmed;
      const payload = {
        userMessage: outboundMessage,
        context: cachedContext,
      };

      const response = await axios.post(CHAT_URL, payload);

      const assistantEntry = {
        id: `assistant-${Date.now()}`,
        role: "assistant",
        content:
          response.data?.assistantMessage ||
          "Jeg fandt ikke et svar denne gang, men du kan prove igen.",
        timestamp: new Date().toISOString(),
      };

      setMessages((prev) => [...prev, assistantEntry]);
    } catch (error) {
      const assistantEntry = {
        id: `assistant-error-${Date.now()}`,
        role: "assistant",
        content: `Jeg kunne ikke hente et svar: ${extractChatError(error)}`,
        timestamp: new Date().toISOString(),
      };

      setMessages((prev) => [...prev, assistantEntry]);
      setStatusMessage(
        "Forbindelsen fejlede. Sikr dig at backend kører på https://localhost:7083."
      );
    } finally {
      setIsSending(false);
    }
  };

  const handleSubmit = (event) => {
    event.preventDefault();
    void sendMessage();
  };

  const handleTextareaKeyDown = (event) => {
    if (event.key === "Enter" && !event.shiftKey) {
      event.preventDefault();
      void sendMessage();
    }
  };

  return (
    <div className="ai-widget">
      {isOpen && (
        <section
          id={panelId}
          className="ai-widget-panel"
          role="dialog"
          aria-label="BoligMatch AI chat"
        >
          <div className="ai-widget-header">
            <div>
              <p className="eyebrow-text">AI chat</p>
              <p className="ai-widget-title">BoligMatch AI</p>
            </div>
            <button
              type="button"
              className="ai-widget-close"
              onClick={() => setIsOpen(false)}
            >
              Luk
            </button>
          </div>
          <div className="ai-widget-body">
            <div className="ai-widget-history" ref={historyRef}>
              {messages.map((message) => (
                <div
                  key={message.id}
                  className={`chat-message ai-widget-message ${message.role}`}
                >
                  <div className="chat-message-meta">
                    <span>
                      {message.role === "assistant" ? "BoligMatch AI" : "Dig"}
                    </span>
                    <time dateTime={message.timestamp}>
                      {formatChatTimestamp(message.timestamp)}
                    </time>
                  </div>
                  <p>{message.content}</p>
                </div>
              ))}
            </div>
            <div className="ai-widget-hints">
              <span className={`chat-hint ${isSending ? "loading" : ""}`}>
                {isSending
                  ? "BoligMatch AI skriver..."
                  : "Skriv en kort beskrivelse af dine behov."}
              </span>
              {statusMessage && <span className="chat-hint error">{statusMessage}</span>}
            </div>
            <form className="ai-widget-form" onSubmit={handleSubmit}>
              <label className="visually-hidden" htmlFor={inputId}>
                Din besked til BoligMatch AI
              </label>
              <textarea
                id={inputId}
                ref={inputRef}
                className="ai-widget-input"
                placeholder="Fx. 'Vi leder efter bolig i 9000 til 3 mio.'"
                value={userMessage}
                onChange={(event) => setUserMessage(event.target.value)}
                onKeyDown={handleTextareaKeyDown}
                rows={3}
              />
              <button
                type="submit"
                className="primary-link ai-widget-send"
                disabled={isSending || !userMessage.trim()}
              >
                {isSending ? "Sender..." : "Send"}
              </button>
            </form>
          </div>
        </section>
      )}
      <button
        type="button"
        className="ai-prompt ai-widget-trigger"
        aria-label={isOpen ? "Luk AI chat" : "Åben AI chat"}
        aria-expanded={isOpen}
        aria-controls={panelId}
        onClick={() => setIsOpen((prev) => !prev)}
      >
        AI
      </button>
    </div>
  );
}
