import { useEffect, useState, type CSSProperties } from 'react';
import { Link } from 'react-router-dom';
import { listPatients, type Patient } from '../api/patients';
import { useAuth } from '../context/AuthContext';

const cellStyle: CSSProperties = {
  padding: '0.75rem 1rem',
  textAlign: 'left',
  verticalAlign: 'middle',
  borderBottom: '1px solid #e5e7eb',
};

const headerCellStyle: CSSProperties = {
  ...cellStyle,
  fontSize: '0.75rem',
  fontWeight: 600,
  textTransform: 'uppercase',
  letterSpacing: '0.05em',
  color: '#6b7280',
  background: '#f9fafb',
  borderBottom: '2px solid #d1d5db',
};

export function PatientListPage() {
  const { logout } = useAuth();
  const [patients, setPatients] = useState<Patient[] | null>(null);
  const [error, setError] = useState<string | null>(null);

  useEffect(() => {
    let cancelled = false;

    listPatients()
      .then((result) => {
        if (!cancelled) {
          setPatients(result);
        }
      })
      .catch((caught: unknown) => {
        // A 401 has already been handled globally by the api client (session cleared and
        // redirected), so anything landing here is a different failure worth showing.
        if (!cancelled) {
          setError(caught instanceof Error ? caught.message : 'Could not load patients.');
        }
      });

    return () => {
      cancelled = true;
    };
  }, []);

  return (
    <main style={{ maxWidth: '50rem', margin: '2rem auto', fontFamily: 'system-ui' }}>
      <header style={{ display: 'flex', justifyContent: 'space-between', alignItems: 'center' }}>
        <h1>Patients</h1>
        <button type="button" data-testid="logout-button" onClick={logout}>
          Sign out
        </button>
      </header>

      <p>
        <Link to="/patients/new" data-testid="register-patient-link">
          Register a new patient
        </Link>
      </p>

      {error !== null && (
        <p data-testid="patient-list-error" role="alert">
          {error}
        </p>
      )}

      {patients === null && error === null && <p>Loading…</p>}

      {patients !== null && patients.length === 0 && (
        <p data-testid="empty-patient-list">No patients registered yet.</p>
      )}

      {patients !== null && patients.length > 0 && (
        <table
          data-testid="patient-list"
          style={{
            width: '100%',
            tableLayout: 'fixed',
            borderCollapse: 'collapse',
            border: '1px solid #e5e7eb',
          }}
        >
          <colgroup>
            <col style={{ width: '35%' }} />
            <col style={{ width: '20%' }} />
            <col style={{ width: '15%' }} />
            <col style={{ width: '30%' }} />
          </colgroup>
          <thead>
            <tr>
              <th style={headerCellStyle}>Name</th>
              <th style={headerCellStyle}>Date of birth</th>
              <th style={headerCellStyle}>Sex</th>
              <th style={headerCellStyle}>Contact</th>
            </tr>
          </thead>
          <tbody>
            {patients.map((patient) => (
              <tr key={patient.id} data-testid="patient-row">
                <td style={cellStyle}>
                  <Link to={`/patients/${patient.id}`}>
                    {patient.lastName}, {patient.firstName}
                  </Link>
                </td>
                <td style={{ ...cellStyle, fontVariantNumeric: 'tabular-nums' }}>{patient.dateOfBirth}</td>
                <td style={cellStyle}>{patient.sex}</td>
                <td style={{ ...cellStyle, overflow: 'hidden', textOverflow: 'ellipsis', whiteSpace: 'nowrap' }}>
                  {patient.phoneNumber ?? patient.email}
                </td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </main>
  );
}
