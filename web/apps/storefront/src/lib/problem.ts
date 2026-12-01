/**
 * Turns a failed API call into messages for the user.
 * A validation failure carries `errors: { field: [...] }`. Any other failure carries a `title`.
 */
export function problemMessages(error: unknown): string[] {
  if (error instanceof Error) {
    return ['The server could not be reached. Try again.'];
  }

  const problem = typeof error === 'object' && error !== null ? (error as Record<string, unknown>) : {};

  if (typeof problem.errors === 'object' && problem.errors !== null) {
    const messages = Object.values(problem.errors).flat().filter((message) => typeof message === 'string');
    if (messages.length > 0) {
      return messages;
    }
  }

  if (typeof problem.title === 'string' && problem.title !== '') {
    return [problem.title];
  }

  switch (problem.status) {
    case 401:
      return ['Your session has ended. Sign in again.'];
    case 403:
      return ['You do not have permission to do this.'];
    default:
      return ['The request failed. Try again.'];
  }
}
