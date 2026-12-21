import { HttpClient } from '@angular/common/http';
import { Injectable } from '@angular/core';
import {
  Account, BankTransaction, Loan, LoanPayoffResponse, NotificationItem, SavingsGoal, UserSummary
} from './models';

@Injectable({ providedIn: 'root' })
export class BankingApi {
  constructor(private readonly http: HttpClient) {}

  account() { return this.http.get<Account>('/api/accounts/my'); }
  openAccount() { return this.http.post<Account>('/api/accounts/open', {}); }
  transactions() { return this.http.get<BankTransaction[]>('/api/transactions/my'); }
  deposit(amount: number) { return this.http.post<BankTransaction>('/api/transactions/deposit', { amount }); }
  withdraw(amount: number) { return this.http.post<BankTransaction>('/api/transactions/withdraw', { amount }); }
  transfer(toAccountNumber: string, amount: number) {
    return this.http.post<BankTransaction>('/api/transactions/transfer', { toAccountNumber, amount });
  }
  goals() { return this.http.get<SavingsGoal[]>('/api/goals/my'); }
  createGoal(name: string, targetAmount: number, autoSaveAmount: number) {
    return this.http.post<SavingsGoal>('/api/goals', { name, targetAmount, autoSaveAmount });
  }
  addToGoal(id: number, amount: number) {
    return this.http.post<SavingsGoal>(`/api/goals/${id}/add`, { amount });
  }
  autoSaveGoals() { return this.http.post<string[]>('/api/goals/auto-save', {}); }
  closeGoal(id: number) { return this.http.delete<void>(`/api/goals/${id}`); }
  loans() { return this.http.get<Loan[]>('/api/loans/my'); }
  applyForLoan(amount: number, months: number, purpose: string, documentTypes: string[]) {
    return this.http.post<Loan>('/api/loans', { amount, months, purpose, documentTypes });
  }
  payOffAllLoans() { return this.http.post<LoanPayoffResponse>('/api/loans/payoff', {}); }
  notifications() { return this.http.get<NotificationItem[]>('/api/notifications/my'); }
  readNotifications() { return this.http.put<void>('/api/notifications/read-all', {}); }

  users() { return this.http.get<UserSummary[]>('/api/auth/users'); }
  accounts() { return this.http.get<Account[]>('/api/accounts'); }
  allTransactions() { return this.http.get<BankTransaction[]>('/api/transactions'); }
  allLoans() { return this.http.get<Loan[]>('/api/loans'); }
  approveLoan(id: number) { return this.http.post<Loan>(`/api/loans/${id}/approve`, {}); }
  rejectLoan(id: number, reason: string) {
    return this.http.post<Loan>(`/api/loans/${id}/reject`, { reason });
  }
}
