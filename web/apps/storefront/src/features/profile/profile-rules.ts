// These rules mirror the backend's shape rules for `UpdateProfileRequest`.
// The backend owns the rules and checks them again.
const minLength = 2;
const maxLength = 200;

export function displayNameError(displayName: string): string | undefined {
  const length = displayName.trim().length;
  return length >= minLength && length <= maxLength
    ? undefined
    : `The display name must be ${minLength} to ${maxLength} characters long.`;
}
