import { useState } from 'react';
import type { FormEvent } from 'react';
import { Link, useNavigate } from 'react-router-dom';
import { registerPatient, type NewPatient } from '../api/patients';

const emptyForm: NewPatient = {
  firstName: '',
  lastName: '',
  dateOfBirth: '',
  sex: 'Unspecified',
  phoneNumber: '',
  email: '',
  street: '',
  city: '',
  state: '',
  postalCode: '',
};

export function RegisterPatientPage() {
  const navigate = useNavigate();
  const [form, setForm] = useState<NewPatient>(emptyForm);
  const [error, setError] = useState<string | null>(null);
  const [isSubmitting, setIsSubmitting] = useState(false);

  function update<K extends keyof NewPatient>(field: K, value: NewPatient[K]) {
    setForm((current) => ({ ...current, [field]: value }));
  }

  async function handleSubmit(event: FormEvent<HTMLFormElement>) {
    event.preventDefault();
    setError(null);
    setIsSubmitting(true);

    try {
      // Send blank optional fields as null so ContactInfo sees "absent", not "empty".
      const created = await registerPatient({
        ...form,
        phoneNumber: form.phoneNumber?.trim() ? form.phoneNumber : null,
        email: form.email?.trim() ? form.email : null,
      });
      navigate(`/patients/${created.id}`, { replace: true });
    } catch (caught: unknown) {
      // The API returns the domain's own message in ProblemDetails.detail, which the api
      // client has already unwrapped into the Error message.
      setError(caught instanceof Error ? caught.message : 'Could not register the patient.');
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main style={{ maxWidth: '30rem', margin: '2rem auto', fontFamily: 'system-ui' }}>
      <h1>Register a patient</h1>

      <form onSubmit={handleSubmit} noValidate>
        <label htmlFor="firstName">First name</label>
        <input
          id="firstName"
          value={form.firstName}
          onChange={(event) => update('firstName', event.target.value)}
        />

        <label htmlFor="lastName">Last name</label>
        <input
          id="lastName"
          value={form.lastName}
          onChange={(event) => update('lastName', event.target.value)}
        />

        <label htmlFor="dateOfBirth">Date of birth</label>
        <input
          id="dateOfBirth"
          type="date"
          value={form.dateOfBirth}
          onChange={(event) => update('dateOfBirth', event.target.value)}
        />

        <label htmlFor="sex">Sex</label>
        <select id="sex" value={form.sex} onChange={(event) => update('sex', event.target.value)}>
          <option value="Female">Female</option>
          <option value="Male">Male</option>
          <option value="Other">Other</option>
          <option value="Unspecified">Unspecified</option>
        </select>

        <label htmlFor="phoneNumber">Phone number</label>
        <input
          id="phoneNumber"
          value={form.phoneNumber ?? ''}
          onChange={(event) => update('phoneNumber', event.target.value)}
        />

        <label htmlFor="email">Email</label>
        <input
          id="email"
          value={form.email ?? ''}
          onChange={(event) => update('email', event.target.value)}
        />

        <label htmlFor="street">Street</label>
        <input
          id="street"
          value={form.street}
          onChange={(event) => update('street', event.target.value)}
        />

        <label htmlFor="city">City</label>
        <input id="city" value={form.city} onChange={(event) => update('city', event.target.value)} />

        <label htmlFor="state">State</label>
        <input
          id="state"
          value={form.state}
          onChange={(event) => update('state', event.target.value)}
        />

        <label htmlFor="postalCode">Postal code</label>
        <input
          id="postalCode"
          value={form.postalCode}
          onChange={(event) => update('postalCode', event.target.value)}
        />

        <button type="submit" disabled={isSubmitting}>
          {isSubmitting ? 'Registering…' : 'Register patient'}
        </button>

        {error !== null && (
          <p data-testid="register-error" role="alert">
            {error}
          </p>
        )}
      </form>

      <p>
        <Link to="/patients">Back to patients</Link>
      </p>
    </main>
  );
}
