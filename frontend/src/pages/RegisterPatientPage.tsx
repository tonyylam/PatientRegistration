import { useState } from "react";
import type { CSSProperties, FormEvent, ReactNode } from "react";
import { Link, useNavigate } from "react-router-dom";
import { registerPatient, type NewPatient } from "../api/patients";

const emptyForm: NewPatient = {
  firstName: "",
  lastName: "",
  dateOfBirth: "",
  sex: "Unspecified",
  phoneNumber: "",
  email: "",
  street: "",
  city: "",
  state: "",
  postalCode: "",
};

const groupStyle: CSSProperties = {
  display: "grid",
  gridTemplateColumns: "1fr 1fr",
  gap: "1rem",
  margin: "0 0 1.5rem",
  padding: "1rem",
  border: "1px solid #e5e7eb",
};

const legendStyle: CSSProperties = {
  padding: "0 0.5rem",
  fontSize: "0.75rem",
  fontWeight: 600,
  textTransform: "uppercase",
  letterSpacing: "0.05em",
  color: "#6b7280",
};

const controlStyle: CSSProperties = {
  boxSizing: "border-box",
  width: "100%",
  height: "2.25rem",
  padding: "0 0.5rem",
  font: "inherit",
};

// Label above its control, so every control in a column shares a left edge and width.
function Field({
  id,
  label,
  span = false,
  children,
}: {
  id: string;
  label: string;
  span?: boolean;
  children: ReactNode;
}) {
  return (
    <div
      style={{
        display: "flex",
        flexDirection: "column",
        gap: "0.25rem",
        gridColumn: span ? "1 / -1" : undefined,
      }}
    >
      <label htmlFor={id} style={{ fontSize: "0.875rem", fontWeight: 500 }}>
        {label}
      </label>
      {children}
    </div>
  );
}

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
      setError(
        caught instanceof Error
          ? caught.message
          : "Could not register the patient.",
      );
    } finally {
      setIsSubmitting(false);
    }
  }

  return (
    <main
      style={{
        maxWidth: "36rem",
        margin: "2rem auto",
        fontFamily: "system-ui",
      }}
    >
      <h1>Register a patient</h1>

      <form onSubmit={handleSubmit} noValidate>
        <fieldset style={groupStyle}>
          <legend style={legendStyle}>Personal</legend>
          <Field id="firstName" label="First name">
            <input
              id="firstName"
              style={controlStyle}
              value={form.firstName}
              onChange={(event) => update("firstName", event.target.value)}
            />
          </Field>
          <Field id="lastName" label="Last name">
            <input
              id="lastName"
              style={controlStyle}
              value={form.lastName}
              onChange={(event) => update("lastName", event.target.value)}
            />
          </Field>
          <Field id="dateOfBirth" label="Date of birth">
            <input
              id="dateOfBirth"
              type="date"
              style={controlStyle}
              value={form.dateOfBirth}
              onChange={(event) => update("dateOfBirth", event.target.value)}
            />
          </Field>
          <Field id="sex" label="Sex">
            <select
              id="sex"
              style={controlStyle}
              value={form.sex}
              onChange={(event) => update("sex", event.target.value)}
            >
              <option value="Female">Female</option>
              <option value="Male">Male</option>
              <option value="Other">Other</option>
              <option value="Unspecified">Unspecified</option>
            </select>
          </Field>
        </fieldset>

        <fieldset style={groupStyle}>
          <legend style={legendStyle}>Contact</legend>
          <Field id="phoneNumber" label="Phone number">
            <input
              id="phoneNumber"
              style={controlStyle}
              value={form.phoneNumber ?? ""}
              onChange={(event) => update("phoneNumber", event.target.value)}
            />
          </Field>
          <Field id="email" label="Email">
            <input
              id="email"
              style={controlStyle}
              value={form.email ?? ""}
              onChange={(event) => update("email", event.target.value)}
            />
          </Field>
        </fieldset>

        <fieldset style={groupStyle}>
          <legend style={legendStyle}>Address</legend>
          <Field id="street" label="Street" span>
            <input
              id="street"
              style={controlStyle}
              value={form.street}
              onChange={(event) => update("street", event.target.value)}
            />
          </Field>
          <Field id="city" label="City">
            <input
              id="city"
              style={controlStyle}
              value={form.city}
              onChange={(event) => update("city", event.target.value)}
            />
          </Field>
          <Field id="state" label="State">
            <input
              id="state"
              style={controlStyle}
              value={form.state}
              onChange={(event) => update("state", event.target.value)}
            />
          </Field>
          <Field id="postalCode" label="Postal code">
            <input
              id="postalCode"
              style={controlStyle}
              value={form.postalCode}
              onChange={(event) => update("postalCode", event.target.value)}
            />
          </Field>
        </fieldset>

        <div style={{ display: "flex", alignItems: "center", gap: "1rem" }}>
          <button type="submit" disabled={isSubmitting}>
            {isSubmitting ? "Registering…" : "Register patient"}
          </button>
          {error !== null && (
            <p
              data-testid="register-error"
              role="alert"
              style={{ margin: 0, color: "#b91c1c" }}
            >
              {error}
            </p>
          )}
        </div>
      </form>

      <p>
        <Link to="/patients">Back to patients</Link>
      </p>
    </main>
  );
}
