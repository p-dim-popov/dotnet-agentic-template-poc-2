/** The one place a form shows what is wrong: its own validation messages and the server's. */
export function FormErrors({ messages }: { messages: string[] }) {
  if (messages.length === 0) {
    return null;
  }

  return (
    <ul className="form-error" role="alert" data-testid="form-error">
      {messages.map((message) => (
        <li key={message}>{message}</li>
      ))}
    </ul>
  );
}
