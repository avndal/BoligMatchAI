import React from "react";
import axios from "axios";
import { useQueryClient } from "@tanstack/react-query";
import { CHAT_URL } from "../constants/api";
import { buildCachedChatContext, extractChatError } from "../utils/chat";
import { formatChatTimestamp } from "../utils/format";

export default function AiChatPage() {
  const queryClient = useQueryClient();
  const [messages, setMessages] = React.useState(() => [
    {
      id: "assistant-welcome",
      role: "assistant",
      content:
        "Hej! Jeg er BoligMatch AI. Fortæl lidt om din situation, så foreslår jeg næste skridt.",
      timestamp: new Date().toISOString(),
    },
  ]);
  const [userMessage, setUserMessage] = React.useState("");
  const [isSending, setIsSending] = React.useState(false);
  const [statusMessage, setStatusMessage] = React.useState("");
  const historyRef = React.useRef(null);

  React.useEffect(() => {
    if (historyRef.current) {
      historyRef.current.scrollTo({
        top: historyRef.current.scrollHeight,
        behavior: "smooth",
      });
    }
  }, [messages]);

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
          "Jeg fandt ikke et svar denne gang, men du kan prøve igen.",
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
    <section className="static-page chat-page">
      <div className="chat-page-header">
        <div>
          <p className="eyebrow-text">Chatbot</p>
          <h2>Snak med BoligMatch AI</h2>
        </div>
        <p>
          Beskriv dit boligbudget, favoritområde eller andre krav. AI&apos;en
          svarer med ideer, forklaringer og links der matcher dine præferencer.
        </p>
      </div>

      <div className="chat-history" ref={historyRef}>
        {messages.map((message) => (
          <div key={message.id} className={`chat-message ${message.role}`}>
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

      <div className="chat-hint-row">
        <span className={`chat-hint ${isSending ? "loading" : ""}`}>
          {isSending
            ? "BoligMatch AI skriver..."
            : "Tip: Stil spørgsmål om pris, område, stand eller udlejningsmuligheder."}
        </span>
        {statusMessage && <span className="chat-hint error">{statusMessage}</span>}
      </div>

      <form className="chat-form" onSubmit={handleSubmit}>
        <label className="visually-hidden" htmlFor="chat-message">
          Din besked til BoligMatch AI
        </label>
        <textarea
          id="chat-message"
          className="chat-textarea"
          placeholder="Fx. 'Vi leder efter et rækkehus med fire værelser i Ålborg til 3.5 mio.'"
          value={userMessage}
          onChange={(event) => setUserMessage(event.target.value)}
          onKeyDown={handleTextareaKeyDown}
          rows={4}
        />
        <div className="chat-form-footer">
          <button
            type="submit"
            className="primary-link chat-submit"
            disabled={isSending || !userMessage.trim()}
          >
            {isSending ? "Sender..." : "Send besked"}
          </button>
        </div>
      </form>
    </section>
  );
}
