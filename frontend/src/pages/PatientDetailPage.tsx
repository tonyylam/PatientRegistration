import { useEffect, useState, type CSSProperties } from 'react';
import { Link, useParams } from 'react-router-dom';
import { getPatient, type Patient } from '../api/patients';

const rowCellStyle: CSSProperties = {
  margin: 0,
  padding: '0.75rem 1rem',
  textAlign: 'left',
  alignSelf: 'center',
  borderBottom: '1px solid #e5e7eb',
};

const labelStyle: CSSProperties = {
  ...rowCellStyle,
  fontSize: '0.75rem',
  fontWeight: 600,
  textTransform: 'uppercase',
  letterSpacing: '0.05em',
  color: '#6b7280',
  background: '#f9fafb',
};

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
    <main style={{ maxWidth: '36rem', margin: '2rem auto', fontFamily: 'system-ui' }}>
      <h1>Patient details</h1>

      {error !== null && (
        <p data-testid="patient-detail-error" role="alert">
          {error}
        </p>
      )}

      {patient === null && error === null && <p>Loading…</p>}

      {patient !== null && (
        <dl
          data-testid="patient-detail"
          style={{
            display: 'grid',
            gridTemplateColumns: '10rem 1fr',
            margin: 0,
            border: '1px solid #e5e7eb',
          }}
        >
          <dt style={labelStyle}>Name</dt>
          <dd style={rowCellStyle}>
            {patient.firstName} {patient.lastName}
          </dd>
          <dt style={labelStyle}>Date of birth</dt>
          <dd style={{ ...rowCellStyle, fontVariantNumeric: 'tabular-nums' }}>{patient.dateOfBirth}</dd>
          <dt style={labelStyle}>Sex</dt>
          <dd style={rowCellStyle}>{patient.sex}</dd>
          <dt style={labelStyle}>Phone</dt>
          <dd style={rowCellStyle}>{patient.phoneNumber ?? '—'}</dd>
          <dt style={labelStyle}>Email</dt>
          <dd style={rowCellStyle}>{patient.email ?? '—'}</dd>
          <dt style={labelStyle}>Address</dt>
          <dd style={rowCellStyle}>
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
