import { Navigate, Route, Routes } from 'react-router-dom';
import { RequireAuth } from './components/RequireAuth';
import { AuthProvider } from './context/AuthContext';
import { LoginPage } from './pages/LoginPage';
import { PatientDetailPage } from './pages/PatientDetailPage';
import { PatientListPage } from './pages/PatientListPage';
import { RegisterPatientPage } from './pages/RegisterPatientPage';

export default function App() {
  return (
    <AuthProvider>
      <Routes>
        <Route path="/login" element={<LoginPage />} />
        <Route
          path="/patients"
          element={
            <RequireAuth>
              <PatientListPage />
            </RequireAuth>
          }
        />
        <Route
          path="/patients/new"
          element={
            <RequireAuth>
              <RegisterPatientPage />
            </RequireAuth>
          }
        />
        <Route
          path="/patients/:id"
          element={
            <RequireAuth>
              <PatientDetailPage />
            </RequireAuth>
          }
        />
        <Route path="/" element={<Navigate to="/patients" replace />} />
        <Route path="*" element={<Navigate to="/patients" replace />} />
      </Routes>
    </AuthProvider>
  );
}
