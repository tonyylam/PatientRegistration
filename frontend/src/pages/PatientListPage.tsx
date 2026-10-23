import { useEffect, useState } from 'react';
import { Link } from 'react-router-dom';
import { listPatients, type Patient } from '../api/patients';
import { useAuth } from '../context/AuthContext';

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
        <table data-testid="patient-list">
          <thead>
            <tr>
              <th>Name</th>
              <th>Date of birth</th>
              <th>Sex</th>
              <th>Contact</th>
            </tr>
          </thead>
          <tbody>
            {patients.map((patient) => (
              <tr key={patient.id} data-testid="patient-row">
                <td>
                  <Link to={`/patients/${patient.id}`}>
                    {patient.lastName}, {patient.firstName}
                  </Link>
                </td>
                <td>{patient.dateOfBirth}</td>
                <td>{patient.sex}</td>
                <td>{patient.phoneNumber ?? patient.email}</td>
              </tr>
            ))}
          </tbody>
        </table>
      )}
    </main>
  );
}
