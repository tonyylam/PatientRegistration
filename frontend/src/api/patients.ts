import { apiRequest } from './client';

export interface Patient {
  id: string;
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  sex: string;
  phoneNumber: string | null;
  email: string | null;
  street: string;
  city: string;
  state: string;
  postalCode: string;
}

export interface NewPatient {
  firstName: string;
  lastName: string;
  dateOfBirth: string;
  sex: string;
  phoneNumber: string | null;
  email: string | null;
  street: string;
  city: string;
  state: string;
  postalCode: string;
}

export function listPatients(): Promise<Patient[]> {
  return apiRequest<Patient[]>('/api/patients');
}

export function getPatient(id: string): Promise<Patient> {
  return apiRequest<Patient>(`/api/patients/${id}`);
}

export function registerPatient(patient: NewPatient): Promise<Patient> {
  return apiRequest<Patient>('/api/patients', { method: 'POST', body: patient });
}
