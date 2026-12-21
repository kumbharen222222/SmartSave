import { CommonModule, CurrencyPipe, DatePipe } from '@angular/common';
import { Component, OnInit, inject } from '@angular/core';
import { FormsModule } from '@angular/forms';
import { Router } from '@angular/router';
import { firstValueFrom } from 'rxjs';
import { AuthService } from '../core/auth.service';
import { BankingApi } from '../core/banking-api.service';
import {
  Account, BankTransaction, Loan, NotificationItem, SavingsGoal, UserSummary
} from '../core/models';
import { apiError } from './auth.page';

@Component({
  standalone: true,
  imports: [CommonModule, FormsModule, CurrencyPipe, DatePipe],
  template: `
    <div class="app-shell">
      <aside class="sidebar">
        <a class="brand" href="/"><span class="brand-mark">S</span> SmartSave</a>
        @if (!auth.isAdmin()) {
          <p class="side-label">YOUR SPACE</p>
          <a class="nav-item active" href="#overview">▦ <span>Overview</span></a>
          <a class="nav-item" href="#activity">↗ <span>Transactions</span></a>
          <a class="nav-item" href="#goals">◎ <span>Savings goals</span></a>
          <a class="nav-item" href="#loans">▤ <span>Loans</span></a>
          <a class="nav-item" href="#alerts">♧ <span>Notifications</span>
            @if (unreadCount) { <span class="nav-count">{{ unreadCount }}</span> }
          </a>
        }
        @if (auth.isAdmin()) {
          <p class="side-label admin-label">MANAGEMENT</p>
          <a class="nav-item" href="#admin">⌂ <span>Admin console</span></a>
        }
        <div class="sidebar-bottom">
          <div class="profile-avatar">{{ initials }}</div>
          <div class="profile-copy"><strong>{{ auth.user()?.name }}</strong><small>{{ auth.user()?.role }}</small></div>
          <button class="icon-button" title="Sign out" (click)="logout()">↪</button>
        </div>
      </aside>

      <main class="main-content">
        <header class="topbar">
          <div><p class="eyebrow">PERSONAL BANKING</p><h1>Good {{ greeting }}, {{ firstName }} <span class="wave">✦</span></h1></div>
          <div class="topbar-actions"><span class="secure-pill"><i></i> Secure session</span><button class="icon-button notification-button" title="Refresh dashboard" (click)="refresh()">⟳</button></div>
        </header>

        @if (notice) { <div class="notice success">{{ notice }} <button (click)="notice = ''">×</button></div> }
        @if (error) { <div class="notice error">{{ error }} <button (click)="error = ''">×</button></div> }
        @if (loading) { <div class="loading-line">Updating your dashboard…</div> }

        @if (auth.isAdmin()) {
          <section id="overview" class="summary-grid">
            <article class="balance-card">
              <div class="card-top"><span class="card-label">TOTAL CUSTOMER BALANCES</span><span class="balance-icon">₹</span></div>
              <h2>{{ totalAccountBalance | currency:'INR':'symbol':'1.2-2' }}</h2>
              <p class="balance-caption">Across {{ accounts.length }} customer accounts</p>
              <div class="balance-footer"><span>◈ &nbsp;SmartSave operations</span><span>{{ customerCount }} customers</span></div>
            </article>
            <article class="stat-card"><div class="stat-heading"><span class="stat-icon mint">♙</span><span class="stat-label">CUSTOMERS</span></div><strong>{{ customerCount }}</strong><small>Registered customer accounts</small></article>
            <article class="stat-card"><div class="stat-heading"><span class="stat-icon lavender">▤</span><span class="stat-label">PENDING LOANS</span></div><strong>{{ pendingLoans.length }}</strong><small>{{ adminLoans.length }} total loan applications</small><a class="subtle-link" href="#admin">Review applications →</a></article>
          </section>
        } @else {
        <section id="overview" class="summary-grid">
          <article class="balance-card">
            <div class="card-top"><span class="card-label">TOTAL ACCOUNT BALANCE</span><span class="balance-icon">₹</span></div>
            @if (account) {
              <h2>{{ account.balance | currency:'INR':'symbol':'1.2-2' }}</h2>
              <div class="account-meta"><span>Account ending {{ account.accountNumber.slice(-4) }}</span><button class="text-button light" (click)="copyAccount()">Copy number</button></div>
            } @else {
              <h2>—</h2><p class="balance-caption">Open your free account to get started.</p>
              <button class="button light-button" (click)="openAccount()">Open an account</button>
            }
            <div class="balance-footer"><span>◈ &nbsp;SmartSave Everyday</span><span>•••• {{ account?.accountNumber?.slice(-4) || '0000' }}</span></div>
          </article>
          <article class="stat-card"><div class="stat-heading"><span class="stat-icon mint">↗</span><span class="stat-label">SAVED TOWARDS GOALS</span></div><strong>{{ totalSaved | currency:'INR':'symbol':'1.0-0' }}</strong><small>Across {{ goals.length }} active {{ goals.length === 1 ? 'goal' : 'goals' }}</small><div class="mini-track"><i [style.width.%]="goalProgress"></i></div></article>
          <article class="stat-card"><div class="stat-heading"><span class="stat-icon lavender">▤</span><span class="stat-label">ACTIVE LOANS</span></div><strong>{{ activeLoans.length }}</strong><small>{{ activeLoans.length ? (activeLoans[0].emi | currency:'INR':'symbol':'1.0-0') + ' estimated monthly EMI' : 'No active loan repayments' }}</small><a class="subtle-link" href="#loans">View loan details →</a></article>
        </section>

        <section class="content-grid">
          <article class="panel quick-panel">
            <div class="section-heading"><div><p class="eyebrow">AT YOUR FINGERTIPS</p><h2>Quick actions</h2></div></div>
            <div class="actions-grid">
              <button class="action-tile" (click)="showMoney = !showMoney"><span class="action-icon green">＋</span><strong>Add money</strong><small>Deposit into account</small></button>
              <button class="action-tile" (click)="showMoney = !showMoney"><span class="action-icon orange">−</span><strong>Withdraw</strong><small>Move money out</small></button>
              <button class="action-tile" (click)="showTransfer = !showTransfer"><span class="action-icon blue">⇄</span><strong>Transfer</strong><small>Send to an account</small></button>
              <button class="action-tile" (click)="showGoalForm = !showGoalForm"><span class="action-icon violet">◎</span><strong>New savings goal</strong><small>Plan what matters</small></button>
            </div>
            @if (showMoney) {
              <form class="inline-form" (ngSubmit)="moveMoney()">
                <label>Amount (₹)<input type="number" name="moneyAmount" [(ngModel)]="moneyAmount" min="1" step="0.01" required /></label>
                <button class="button primary" type="submit">Deposit</button>
                <button class="button secondary" type="button" (click)="withdrawMoney()">Withdraw</button>
              </form>
            }
            @if (showTransfer) {
              <form class="inline-form" (ngSubmit)="transferMoney()">
                <label>Recipient account number<input name="recipient" [(ngModel)]="recipient" placeholder="SS12345678" required /></label>
                <label>Amount (₹)<input type="number" name="transferAmount" [(ngModel)]="transferAmount" min="1" step="0.01" required /></label>
                <button class="button primary" type="submit">Send transfer</button>
              </form>
            }
          </article>

          <article id="activity" class="panel activity-panel">
            <div class="section-heading"><div><p class="eyebrow">YOUR ACCOUNT</p><h2>Recent activity</h2></div><a class="subtle-link" href="#activity">All activity</a></div>
            @if (transactions.length) {
              <div class="transaction-list">
                @for (item of transactions.slice(0, 5); track item.id) {
                  <div class="transaction-row">
                    <span class="transaction-icon" [class.credit]="item.amount > 0">{{ item.amount > 0 ? '↓' : '↑' }}</span>
                    <div class="transaction-info"><strong>{{ item.type }}</strong><small>{{ item.note || 'Account activity' }} · {{ item.createdAt | date:'MMM d, h:mm a' }}</small></div>
                    <strong class="transaction-amount" [class.positive]="item.amount > 0">{{ item.amount > 0 ? '+' : '' }}{{ item.amount | currency:'INR':'symbol':'1.2-2' }}</strong>
                  </div>
                }
              </div>
            } @else { <div class="empty-state"><span>↗</span><strong>No transactions yet</strong><small>Your account activity will show up here.</small></div> }
          </article>
        </section>

        @if (showGoalForm) {
          <section class="panel form-panel">
            <div class="section-heading"><div><p class="eyebrow">START SAVING</p><h2>Create a savings goal</h2></div><button class="icon-button" (click)="showGoalForm = false">×</button></div>
            <form class="form-row" (ngSubmit)="createGoal()">
              <label>Goal name<input name="goalName" [(ngModel)]="goalName" placeholder="e.g. Summer trip" required /></label>
              <label>Target amount (₹)<input type="number" name="goalTarget" [(ngModel)]="goalTarget" min="1" step="0.01" required /></label>
              <label>Auto-save per cycle (₹)<input type="number" name="goalAuto" [(ngModel)]="goalAuto" min="0" step="0.01" /></label>
              <button class="button primary" type="submit">Create goal</button>
            </form>
          </section>
        }
        <section id="goals" class="panel goals-panel">
          <div class="section-heading"><div><p class="eyebrow">SMALL STEPS, BIG PLANS</p><h2>Your savings goals</h2></div><button class="button secondary" (click)="autoSave()">↗ Auto-save all</button></div>
          @if (goals.length) {
            <div class="goals-grid">
              @for (goal of goals; track goal.id) {
                <article class="goal-card">
                  <div class="goal-head"><span class="goal-icon">{{ goal.icon || '◎' }}</span><button class="icon-button" title="Close goal" (click)="closeGoal(goal)">×</button></div>
                  <h3>{{ goal.name }}</h3><div class="goal-amounts"><strong>{{ goal.savedAmount | currency:'INR':'symbol':'1.0-0' }}</strong><span>of {{ goal.targetAmount | currency:'INR':'symbol':'1.0-0' }}</span></div>
                  <div class="progress-track"><i [style.width.%]="progress(goal.savedAmount, goal.targetAmount)"></i></div>
                  <div class="goal-foot"><span>{{ progress(goal.savedAmount, goal.targetAmount) }}% complete</span><span>{{ goal.autoSaveAmount ? ('Auto-save ' + (goal.autoSaveAmount | currency:'INR':'symbol':'1.0-0')) : 'Manual saving' }}</span></div>
                  @if (!goal.isCompleted) {
                    <form class="goal-add" (ngSubmit)="addToGoal(goal)">
                      <input type="number" [name]="'goalAdd' + goal.id" [(ngModel)]="goalAddAmounts[goal.id]" min="1" step="0.01" placeholder="Add amount ₹" required />
                      <button class="button small primary" type="submit">Add</button>
                    </form>
                  } @else { <p class="completed-label">✓ Goal reached</p> }
                </article>
              }
            </div>
          } @else { <div class="empty-state"><span>◎</span><strong>Your next big thing starts here</strong><small>Create a goal and watch your progress grow.</small><button class="button primary" (click)="showGoalForm = true">Create your first goal</button></div> }
        </section>

        <section id="loans" class="content-grid lower-grid">
          <article class="panel loans-panel">
            <div class="section-heading"><div><p class="eyebrow">FLEXIBLE FINANCING</p><h2>Your loans</h2></div></div>
            @if (loans.length) {
              <div class="loan-list">@for (loan of loans; track loan.id) {
                <div class="loan-row">
                  <div class="loan-badge">₹</div>
                  <div class="loan-copy">
                    <strong>{{ loan.purpose }}</strong>
                    <small>{{ loan.amount | currency:'INR':'symbol':'1.0-0' }} · {{ loan.months }} months · EMI {{ loan.emi | currency:'INR':'symbol':'1.0-0' }}</small>
                    @if (loan.documents.length) { <small>Provided documents: {{ providedDocuments(loan) }}</small> }
                    @if (loan.rejectionReason) { <small class="rejection-reason">Rejection reason: {{ loan.rejectionReason }}</small> }
                  </div>
                  <span class="status" [class]="loan.status.toLowerCase()">{{ loan.status }}</span>
                </div>
              }</div>
            } @else { <div class="empty-inline">No loan applications yet.</div> }
            @if (activeLoans.length) {
              <div class="payoff-card">
                <div><strong>Pay off all approved loans</strong><small>One payment of the original principal; installments and interest are not tracked.</small></div>
                <button class="button secondary" type="button" (click)="payOffAllLoans()">Pay {{ activeLoanPayoffTotal | currency:'INR':'symbol':'1.0-2' }}</button>
              </div>
            }
            <form class="loan-form" novalidate (ngSubmit)="applyLoan()">
              <h3>Apply for a personal loan</h3>
              <div class="form-row three">
                <label>Amount (₹)<input type="number" name="loanAmount" [(ngModel)]="loanAmount" min="1000" max="500000" step="1000" required /></label>
                <label>Term (months)<input type="number" name="loanMonths" [(ngModel)]="loanMonths" min="3" max="60" required /></label>
                <label>Purpose<input name="loanPurpose" [(ngModel)]="loanPurpose" placeholder="Travel, education…" required /></label>
              </div>
              <fieldset class="document-checklist">
                <legend>Document checklist</legend>
                <p>Select the documents you are providing. This checklist does not upload or store files.</p>
                <div class="document-options">
                  @for (documentType of loanDocumentOptions; track documentType) {
                    <label>
                      <input type="checkbox" [checked]="selectedLoanDocumentTypes.includes(documentType)" (change)="toggleLoanDocument(documentType, $event)" />
                      {{ documentType }}
                    </label>
                  }
                </div>
              </fieldset>
              <button class="button primary" type="submit">Submit application</button>
            </form>
          </article>
          <article id="alerts" class="panel notifications-panel">
            <div class="section-heading"><div><p class="eyebrow">STAY IN THE LOOP</p><h2>Notifications</h2></div><button class="text-button" (click)="markRead()" [disabled]="!unreadCount">Mark all read</button></div>
            @if (notifications.length) {
              <div class="notification-list">@for (item of notifications.slice(0, 6); track item.id) {
                <div class="notification-row" [class.unread]="!item.isRead"><span class="notification-dot"></span><div><p>{{ item.message }}</p><small>{{ item.createdAt | date:'MMM d, h:mm a' }}</small></div></div>
              }</div>
            } @else { <div class="empty-inline">You're all caught up.</div> }
          </article>
        </section>
        }

        @if (auth.isAdmin()) {
          <section id="admin" class="panel admin-panel">
            <div class="section-heading"><div><p class="eyebrow">SMARTSAVE OPERATIONS</p><h2>Admin console</h2></div></div>
            <div class="admin-stats"><div><small>Customers</small><strong>{{ users.length }}</strong></div><div><small>Bank accounts</small><strong>{{ accounts.length }}</strong></div><div><small>Pending loans</small><strong>{{ pendingLoans.length }}</strong></div></div>
            <h3>Customers</h3>
            @if (users.length) {
              <div class="admin-table"><div class="table-head"><span>Name</span><span>Email</span><span>Role</span><span>Joined</span><span>ID</span></div>
                @for (user of users.slice(0, 8); track user.id) {
                  <div class="table-row"><span><strong>{{ user.name }}</strong></span><span>{{ user.email }}</span><span>{{ user.role }}</span><span>{{ user.createdAt | date:'MMM d, y' }}</span><span>#{{ user.id }}</span></div>
                }
              </div>
            }
            <h3>Loan applications</h3>
            @if (adminLoans.length) {
              <div class="admin-table"><div class="table-head"><span>Applicant</span><span>Purpose</span><span>Amount / EMI</span><span>Status</span><span>Action</span></div>
                @for (loan of adminLoans; track loan.id) {
                  <div class="table-row">
                    <span><strong>{{ loan.customerName || ('Customer #' + loan.userId) }}</strong><small>{{ loan.createdAt | date:'MMM d, y' }}</small></span>
                    <span>{{ loan.purpose }}<small>{{ documentChecklist(loan) }}</small>
                      @if (loan.rejectionReason) { <small class="rejection-reason">Reason: {{ loan.rejectionReason }}</small> }
                    </span>
                    <span>{{ loan.amount | currency:'INR':'symbol':'1.0-0' }} / {{ loan.emi | currency:'INR':'symbol':'1.0-0' }}</span>
                    <span class="status" [class]="loan.status.toLowerCase()">{{ loan.status }}</span>
                    <span class="table-actions">@if (loan.status === 'Pending') { <button class="button small primary" (click)="decideLoan(loan, true)">Approve</button><button class="button small danger" (click)="decideLoan(loan, false)">Reject</button> }</span>
                  </div>
                }
              </div>
            } @else { <div class="empty-inline">No loan applications to review.</div> }
            <h3 class="audit-heading">Recent transactions</h3>
            @if (adminTransactions.length) {
              <div class="admin-table"><div class="table-head"><span>Account</span><span>Type</span><span>Amount</span><span>Balance after</span><span>Date</span></div>
                @for (item of adminTransactions.slice(0, 8); track item.id) {
                  <div class="table-row"><span>{{ item.accountNumber }}</span><span>{{ item.type }}</span><span>{{ item.amount | currency:'INR':'symbol':'1.0-0' }}</span><span>{{ item.balanceAfter | currency:'INR':'symbol':'1.0-0' }}</span><span>{{ item.createdAt | date:'MMM d, h:mm a' }}</span></div>
                }
              </div>
            } @else { <div class="empty-inline">No transactions recorded yet.</div> }
          </section>
        }
        <footer class="footer-note">SmartSave · A little smarter with every step <span>Protected by secure encryption</span></footer>
      </main>
    </div>
  `
})
export class DashboardPage implements OnInit {
  readonly auth = inject(AuthService);
  private readonly api = inject(BankingApi);
  private readonly router = inject(Router);

  account: Account | null = null;
  transactions: BankTransaction[] = [];
  goals: SavingsGoal[] = [];
  loans: Loan[] = [];
  notifications: NotificationItem[] = [];
  users: UserSummary[] = [];
  accounts: Account[] = [];
  adminLoans: Loan[] = [];
  adminTransactions: BankTransaction[] = [];
  loading = false;
  error = '';
  notice = '';
  showMoney = false;
  showTransfer = false;
  showGoalForm = false;
  moneyAmount = 1000;
  transferAmount = 500;
  recipient = '';
  goalName = '';
  goalTarget = 10000;
  goalAuto = 500;
  goalAddAmounts: Record<number, number> = {};
  loanAmount = 50000;
  loanMonths = 12;
  loanPurpose = '';
  readonly loanDocumentOptions = ['ID proof', 'Address proof', 'Income proof', 'Bank statement', 'CIBIL report'];
  selectedLoanDocumentTypes: string[] = [];

  get firstName(): string { return this.auth.user()?.name.split(' ')[0] ?? 'there'; }
  get initials(): string {
    return (this.auth.user()?.name ?? 'S').split(/\s+/).slice(0, 2).map(part => part[0]).join('').toUpperCase();
  }
  get greeting(): string {
    const hour = new Date().getHours();
    return hour < 12 ? 'morning' : hour < 18 ? 'afternoon' : 'evening';
  }
  get totalSaved(): number { return this.goals.reduce((total, goal) => total + goal.savedAmount, 0); }
  get totalAccountBalance(): number {
    return this.accounts.reduce((total, account) => total + account.balance, 0);
  }
  get customerCount(): number {
    return this.users.filter(user => user.role === 'Customer').length;
  }
  get goalProgress(): number {
    const target = this.goals.reduce((total, goal) => total + goal.targetAmount, 0);
    return target ? Math.min(100, this.totalSaved / target * 100) : 0;
  }
  get activeLoans(): Loan[] { return this.loans.filter(loan => loan.status === 'Approved'); }
  get activeLoanPayoffTotal(): number {
    return this.activeLoans.reduce((total, loan) => total + loan.amount, 0);
  }
  get pendingLoans(): Loan[] { return this.adminLoans.filter(loan => loan.status === 'Pending'); }
  get unreadCount(): number { return this.notifications.filter(item => !item.isRead).length; }

  ngOnInit(): void { void this.refresh(); }

  async refresh(): Promise<void> {
    this.loading = true;
    this.error = '';
    const jobs: Promise<void>[] = [];
    if (this.auth.isAdmin()) {
      jobs.push(
        firstValueFrom(this.api.users()).then(value => { this.users = value; }).catch(error => { this.error = apiError(error); }),
        firstValueFrom(this.api.accounts()).then(value => { this.accounts = value; }).catch(error => { this.error = apiError(error); }),
        firstValueFrom(this.api.allLoans()).then(value => { this.adminLoans = value; }).catch(error => { this.error = apiError(error); }),
        firstValueFrom(this.api.allTransactions()).then(value => { this.adminTransactions = value; }).catch(error => { this.error = apiError(error); })
      );
    } else {
      jobs.push(
        firstValueFrom(this.api.account()).then(value => { this.account = value; }).catch(error => {
          if ((error as { status?: number }).status === 404) this.account = null;
          else this.error = apiError(error);
        }),
        firstValueFrom(this.api.transactions()).then(value => { this.transactions = value; }).catch(error => { this.error = apiError(error); }),
        firstValueFrom(this.api.goals()).then(value => { this.goals = value; }).catch(error => { this.error = apiError(error); }),
        firstValueFrom(this.api.loans()).then(value => { this.loans = value; }).catch(error => { this.error = apiError(error); }),
        firstValueFrom(this.api.notifications()).then(value => { this.notifications = value; }).catch(error => { this.error = apiError(error); })
      );
    }
    await Promise.all(jobs);
    this.loading = false;
  }

  progress(saved: number, target: number): number {
    return target > 0 ? Math.min(100, Math.round(saved / target * 100)) : 0;
  }

  async openAccount(): Promise<void> {
    await this.perform(() => firstValueFrom(this.api.openAccount()), 'Your account is ready.');
  }
  async moveMoney(): Promise<void> {
    await this.perform(() => firstValueFrom(this.api.deposit(this.moneyAmount)), 'Money deposited successfully.');
  }
  async withdrawMoney(): Promise<void> {
    await this.perform(() => firstValueFrom(this.api.withdraw(this.moneyAmount)), 'Withdrawal completed.');
  }
  async transferMoney(): Promise<void> {
    await this.perform(() => firstValueFrom(this.api.transfer(this.recipient.trim(), this.transferAmount)), 'Transfer completed.');
  }
  async createGoal(): Promise<void> {
    await this.perform(() => firstValueFrom(this.api.createGoal(this.goalName, this.goalTarget, this.goalAuto)), 'Savings goal created.');
    this.goalName = '';
    this.showGoalForm = false;
  }
  async addToGoal(goal: SavingsGoal): Promise<void> {
    const amount = this.goalAddAmounts[goal.id];
    await this.perform(() => firstValueFrom(this.api.addToGoal(goal.id, amount)), `Added to ${goal.name}.`);
    this.goalAddAmounts[goal.id] = 0;
  }
  async autoSave(): Promise<void> {
    await this.perform(() => firstValueFrom(this.api.autoSaveGoals()), 'Auto-save completed for eligible goals.');
  }
  async closeGoal(goal: SavingsGoal): Promise<void> {
    if (!confirm(`Close "${goal.name}" and return its saved balance to your account?`)) return;
    await this.perform(() => firstValueFrom(this.api.closeGoal(goal.id)), `${goal.name} was closed and returned.`);
  }
  async applyLoan(): Promise<void> {
    this.error = '';
    this.notice = '';
    if (!Number.isFinite(this.loanAmount) || this.loanAmount < 1000 ||
        this.loanAmount > 500000 || this.loanAmount % 1000 !== 0) {
      this.error = 'Enter a loan amount between ₹1,000 and ₹5,00,000 in increments of ₹1,000.';
      return;
    }
    if (!Number.isInteger(this.loanMonths) || this.loanMonths < 3 || this.loanMonths > 60) {
      this.error = 'Choose a loan term between 3 and 60 months.';
      return;
    }
    if (!this.loanPurpose.trim()) {
      this.error = 'Enter a purpose for the loan before submitting.';
      return;
    }
    if (this.selectedLoanDocumentTypes.length === 0) {
      this.error = 'Select at least one document from the checklist.';
      return;
    }

    const submitted = await this.perform(
      () => firstValueFrom(this.api.applyForLoan(
        this.loanAmount,
        this.loanMonths,
        this.loanPurpose.trim(),
        this.selectedLoanDocumentTypes
      )),
      'Loan application submitted.'
    );
    if (submitted) {
      this.loanPurpose = '';
      this.selectedLoanDocumentTypes = [];
    }
  }
  toggleLoanDocument(documentType: string, event: Event): void {
    const target = event.target;
    if (!(target instanceof HTMLInputElement)) return;
    this.selectedLoanDocumentTypes = target.checked
      ? [...new Set([...this.selectedLoanDocumentTypes, documentType])]
      : this.selectedLoanDocumentTypes.filter(item => item !== documentType);
  }
  providedDocuments(loan: Loan): string {
    const provided = loan.documents.filter(document => document.isProvided).map(document => document.documentType);
    return provided.length ? provided.join(', ') : 'None selected';
  }
  documentChecklist(loan: Loan): string {
    if (!loan.documents.length) return 'No checklist data';
    const provided = loan.documents.filter(document => document.isProvided).map(document => document.documentType);
    const missing = loan.documents.filter(document => !document.isProvided).map(document => document.documentType);
    return `Provided: ${provided.join(', ') || 'none'} · Not selected: ${missing.join(', ') || 'none'}`;
  }
  async payOffAllLoans(): Promise<void> {
    if (!this.activeLoans.length) return;
    const amount = this.activeLoanPayoffTotal;
    if (!confirm(`Pay off all ${this.activeLoans.length} approved loan(s) by debiting ${amount.toLocaleString('en-IN', {
      style: 'currency',
      currency: 'INR'
    })} from your account?`)) return;

    await this.perform(
      () => firstValueFrom(this.api.payOffAllLoans()),
      `All approved loans paid off. Principal paid: ₹${amount.toFixed(2)}.`
    );
  }
  async markRead(): Promise<void> {
    await this.perform(() => firstValueFrom(this.api.readNotifications()), 'Notifications marked as read.');
  }
  async decideLoan(loan: Loan, approve: boolean): Promise<void> {
    if (approve) {
      await this.perform(
        () => firstValueFrom(this.api.approveLoan(loan.id)),
        'Loan application approved.'
      );
      return;
    }

    const reason = prompt('Enter a reason for rejecting this loan application:');
    if (reason === null) return;
    if (!reason.trim()) {
      this.error = 'A rejection reason is required.';
      return;
    }
    await this.perform(
      () => firstValueFrom(this.api.rejectLoan(loan.id, reason.trim())),
      'Loan application rejected.'
    );
  }
  async copyAccount(): Promise<void> {
    if (!this.account) return;
    await navigator.clipboard.writeText(this.account.accountNumber);
    this.notice = 'Account number copied.';
  }
  logout(): void {
    this.auth.logout();
    void this.router.navigateByUrl('/login');
  }

  private async perform<T>(action: () => Promise<T>, success: string): Promise<boolean> {
    this.error = '';
    this.notice = '';
    try {
      await action();
      this.notice = success;
      await this.refresh();
      return true;
    } catch (error) {
      this.error = apiError(error);
      return false;
    }
  }
}
