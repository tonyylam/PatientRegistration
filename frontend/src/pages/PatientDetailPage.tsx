import { useEffect, useState } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getPatient, type Patient } from '../api/patients';

export function PatientDetailPage() {
  const { id } = useParams<{ id: string }>();
  const [patient, setPatient] = useState<Patient | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    if (id === undefined) {
      return;
    }

    let cancelled = false;

    getPatient(id)
      .then((result) => {
        if (!cancelled) {
          setPatient(result);
        }
      })
      .catch((caught: unknown) => {
        if (!cancelled) {
          setError(caught instanceof Error ? caught.message : 'Could not load the patient.');
        }
      });

    return () => {
      cancelled = true;
    };
  }, [id]);

  return (
    <main style={{ maxWidth: '30rem', margin: '2rem auto', fontFamily: 'system-ui' }}>
      <h1>Patient details</h1>

      {error !== null && (
        <p data-testid="patient-detail-error" role="alert">
          {error}
        </p>
      )}

      {patient === null && error === null && <p>Loading…</p>}

      {patient !== null && (
        <dl data-testid="patient-detail">
          <dt>Name</dt>
          <dd>
            {patient.firstName} {patient.lastName}
          </dd>
          <dt>Date of birth</dt>
          <dd>{patient.dateOfBirth}</dd>
          <dt>Sex</dt>
          <dd>{patient.sex}</dd>
          <dt>Phone</dt>
          <dd>{patient.phoneNumber ?? '—'}</dd>
          <dt>Email</dt>
          <dd>{patient.email ?? '—'}</dd>
          <dt>Address</dt>
          <dd>
            {patient.street}, {patient.city}, {patient.state} {patient.postalCode}
          </dd>
        </dl>
      )}

      <p>
        <Link to="/patients">Back to patients</Link>
      </p>
    </main>
  );
}
