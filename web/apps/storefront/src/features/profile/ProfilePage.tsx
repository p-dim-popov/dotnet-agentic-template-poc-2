import { useForm } from '@tanstack/react-form';
import { useMutation, useQueryClient } from '@tanstack/react-query';

import { updateProfileMutation } from '../../client/@tanstack/react-query.gen';
import { validationMessages } from '../../lib/form';
import { FormErrors } from '../../lib/FormErrors';
import { problemMessages } from '../../lib/problem';
import { refreshSession, useCan, useSession } from '../auth';
import { displayNameError } from './profile-rules';

/** The customer's profile: for now, the name the shop shows for them. */
export function ProfilePage() {
  const user = useSession();
  const can = useCan();

  if (!user || !can('profile:edit')) {
    return <p className="notice">You do not have permission to edit the profile.</p>;
  }

  return <ProfileForm currentName={user.name} />;
}

function ProfileForm({ currentName }: { currentName: string }) {
  const queryClient = useQueryClient();

  const save = useMutation({
    ...updateProfileMutation(),
    // The header shows the name, so fetch the user again before reporting success.
    onSuccess: () => refreshSession(queryClient),
  });

  const form = useForm({
    defaultValues: { displayName: currentName },
    onSubmit: async ({ value }) => {
      try {
        await save.mutateAsync({ body: { displayName: value.displayName.trim() } });
      } catch {
        // The form shows `save.error`.
      }
    },
  });

  return (
    <form
      className="panel"
      noValidate
      onSubmit={(event) => {
        event.preventDefault();
        // A new attempt clears the outcome of the last one.
        save.reset();
        void form.handleSubmit();
      }}
    >
      <h1>Profile</h1>

      <form.Field name="displayName" validators={{ onChange: ({ value }) => displayNameError(value) }}>
        {(field) => (
          <label>
            Display name
            <input
              type="text"
              autoComplete="name"
              aria-invalid={field.state.meta.errors.length > 0}
              data-testid="display-name-input"
              value={field.state.value}
              onChange={(event) => field.handleChange(event.target.value)}
              onBlur={field.handleBlur}
            />
          </label>
        )}
      </form.Field>

      <form.Subscribe selector={validationMessages}>
        {(messages) => (
          <FormErrors
            messages={messages.length > 0 || !save.isError ? messages : problemMessages(save.error)}
          />
        )}
      </form.Subscribe>

      <form.Subscribe selector={(state) => state.isSubmitting}>
        {(isSubmitting) => (
          <button type="submit" className="primary" disabled={isSubmitting} data-testid="save-profile">
            {isSubmitting ? 'Saving…' : 'Save'}
          </button>
        )}
      </form.Subscribe>

      {save.isSuccess && (
        <p className="success" role="status" data-testid="profile-saved">
          Your profile is saved.
        </p>
      )}
    </form>
  );
}
