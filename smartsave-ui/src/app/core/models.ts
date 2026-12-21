export interface AuthResponse {
  token: string;
  userId: number;
  name: string;
  email: string;
  role: 'Customer' | 'Admin';
}

export interface Account {
  id: number;
  userId: number;
  accountNumber: string;
  holderName: string;
  balance: number;
  createdAt: string;
}

export interface BankTransaction {
  id: number;
  userId: number;
  accountNumber: string;
  type: string;
  amount: number;
  balanceAfter: number;
  note: string;
  createdAt: string;
}

export interface SavingsGoal {
  id: number;
  name: string;
  icon: string;
  targetAmount: number;
  savedAmount: number;
  autoSaveAmount: number;
  isCompleted: boolean;
}

export interface Loan {
  id: number;
  userId: number;
  customerName: string;
  amount: number;
  months: number;
  purpose: string;
  emi: number;
  status: string;
  createdAt: string;
  documents: LoanDocument[];
  rejectionReason: string | null;
}

export interface LoanDocument {
  documentType: string;
  isProvided: boolean;
}

export interface LoanPayoffResponse {
  loansPaid: number;
  amountPaid: number;
  paidAt: string;
}

export interface NotificationItem {
  id: number;
  message: string;
  isRead: boolean;
  createdAt: string;
}

export interface UserSummary {
  id: number;
  name: string;
  email: string;
  role: string;
  createdAt: string;
}
