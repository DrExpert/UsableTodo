const PREF_KEY = 'todoapi_preferences';
const LEGACY_TOKEN_KEY = 'todoapi_jwt';
let csrfToken = null;

const translations = {
  pl: {
    authEyebrow: 'Mniej chaosu, więcej zrobione', authTitle: 'Twoje zadania w jednym miejscu.', authCopy: 'Zaloguj się, aby wrócić do swoich planów i zespołów.', login: 'Logowanie', register: 'Rejestracja', username: 'Nazwa użytkownika', email: 'Adres e-mail', password: 'Hasło', rememberMe: 'Pozostań zalogowany', signIn: 'Zaloguj się', signUp: 'Utwórz konto', authFooter: 'Prosty plan na spokojniejszy dzień.', workspace: 'PRZESTRZEŃ', dashboard: 'Przegląd', activeTasks: 'Aktywne zadania', upcoming: 'Nadchodzące', overdue: 'Zaległe', completed: 'Ukończone', archive: 'Archiwum', yourGroups: 'TWOJE GRUPY', goodDay: 'Miłego dnia', newTask: 'Nowe zadanie', today: 'Dzisiaj', active: 'Aktywne', tasks: 'zadań', groups: 'grup', taskDetails: 'SZCZEGÓŁY ZADANIA', taskName: 'Nazwa zadania', description: 'Opis', group: 'Grupa', privateTask: 'Prywatne', startDate: 'Data rozpoczęcia', dueDate: 'Termin', repeatOptions: 'Powtarzanie (opcjonalnie)', repeat: 'Powtarzaj', never: 'Nigdy', daily: 'Codziennie', weekly: 'Co tydzień', monthly: 'Co miesiąc', everyNDays: 'Co N dni', dayOfMonth: 'Dzień miesiąca', interval: 'Odstęp w dniach', dayNumber: 'Dzień miesiąca (1–31)', countFrom: 'Liczenie od', scheduledDate: 'Daty z harmonogramu', completionDate: 'Ukończenia zadania', missedCycle: 'Zaległy cykl', leaveOverdue: 'Pozostaw zaległe', spawnNext: 'Utwórz kolejne przy odświeżeniu', repeatEnd: 'Koniec cyklu', checklist: 'CHECKLISTA', subtasks: 'Podzadania', add: 'Dodaj', files: 'PLIKI', attachments: 'Załączniki', imagesOnly: 'PNG, JPG lub WebP · do 10 MB', addImage: 'Dodaj zdjęcie', cancel: 'Anuluj', saveTask: 'Zapisz zadanie', teamSpace: 'PRZESTRZEŃ ZESPOŁU', createGroup: 'Utwórz grupę', groupName: 'Nazwa grupy', create: 'Utwórz', dueToday: 'Na dziś i aktywne', dueTodayCopy: 'Zadania, którymi możesz zająć się teraz.', upcomingShort: 'Wkrótce', upcomingCopy: 'Zadania zaplanowane na później.', seeAll: 'Zobacz wszystkie', overdueTitle: 'Masz zaległe zadania', overdueCopy: 'Sprawdź je i zdecyduj, co dalej.', openOverdue: 'Zobacz zaległe', activeCount: 'Aktywne zadania', overdueCount: 'Zaległe zadania', groupCount: 'Twoje grupy', dashboardSubtitle: 'Zobacz, co jest ważne dzisiaj i co czeka później.', activeSubtitle: 'Zadania, które są już gotowe do realizacji.', upcomingSubtitle: 'Zadania z przyszłą datą rozpoczęcia.', overdueSubtitle: 'Zadania po terminie. Możesz je ukończyć, edytować lub ręcznie zarchiwizować.', completedSubtitle: 'Twoje ukończone zadania.', archivedSubtitle: 'Zadania ręcznie przeniesione do archiwum.', groupSubtitle: 'Zadania i członkowie tej grupy.', noActive: 'Brak aktywnych zadań', noActiveCopy: 'Dodaj zadanie, aby zaplanować kolejny krok.', noUpcoming: 'Brak nadchodzących zadań', noUpcomingCopy: 'Zaplanowane zadania pojawią się tutaj.', noOverdue: 'Nie masz zaległych zadań', noOverdueCopy: 'Świetnie — wszystko jest pod kontrolą.', noCompleted: 'Nie ma jeszcze ukończonych zadań', noCompletedCopy: 'Ukończone zadania pojawią się tutaj.', noArchived: 'Archiwum jest puste', noArchivedCopy: 'Zarchiwizowane zadania znajdziesz właśnie tutaj.', noGroups: 'Nie ma jeszcze grup', noGroupsCopy: 'Utwórz grupę i zaproś do niej innych.', noGroupTasks: 'Brak zadań w tej grupie', noGroupTasksCopy: 'Dodaj pierwsze zadanie dla grupy.', createFirstTask: 'Dodaj pierwsze zadanie', createFirstGroup: 'Utwórz grupę', newTaskHint: 'Krótkie, konkretne zadanie ułatwia dobry start.', editTask: 'Edytuj zadanie', addTask: 'Dodaj zadanie', saveChanges: 'Zapisz zmiany', taskCreated: 'Zadanie zostało dodane.', taskSaved: 'Zmiany zapisane.', taskCompleted: 'Zadanie ukończone.', taskReopened: 'Zadanie ponownie aktywne.', taskArchived: 'Zadanie przeniesione do archiwum.', taskRestored: 'Zadanie przywrócone.', groupCreated: 'Grupa została utworzona.', memberAdded: 'Dodano członka do grupy.', groupAlreadyMember: 'Ta osoba już należy do grupy.', userNotFound: 'Nie znaleziono użytkownika z tym adresem e-mail.', ownerOnly: 'Tylko właściciel grupy może dodawać członków.', groupMembers: 'Członkowie', addMember: 'Dodaj osobę po e-mailu', roleOwner: 'Właściciel', roleMember: 'Członek', people: 'osób', archiveTask: 'Archiwizuj', restore: 'Przywróć', completeTask: 'Oznacz jako ukończone', reopenTask: 'Otwórz ponownie', edit: 'Edytuj', delete: 'Usuń', deleteAttachment: 'Usuń załącznik', noAttachments: 'Brak załączników.', noSubtasks: 'Dodaj małe kroki, aby rozbić zadanie.', taskGroup: 'Zadania grupy', todayLabel: 'Dzisiaj', tomorrow: 'Jutro', due: 'Termin', starts: 'Start', noDate: 'Bez terminu', subtaskProgress: 'ukończone', invalidImage: 'Wybierz plik PNG, JPG lub WebP o rozmiarze do 10 MB.', imageUploaded: 'Zdjęcie dodane.', signedOut: 'Wylogowano.', loginFailed: 'Nie udało się zalogować. Sprawdź dane i spróbuj ponownie.', requestFailed: 'Wystąpił błąd. Spróbuj ponownie.', requiredName: 'Wpisz nazwę zadania.', errorPassword: 'Hasło musi mieć co najmniej 15 znaków.', passwordPolicy: 'Hasło musi mieć co najmniej 15 znaków.', registrationAccepted: 'Jeśli możnemy utworzyć konto dla tego adresu, wyślemy link weryfikacyjny. Jeśli masz już konto, zaloguj się. Jeśli wiadomość nie dotrze, ponów rejestrację, aby poprosić o nowy link.', emailVerified: 'Adres e-mail został potwierdzony. Możesz się zalogować.', emailVerificationFailed: 'Link weryfikacyjny jest nieprawidłowy lub wygasł.', inviteInstructions: 'To zaproszenie pozwala utworzyć konto.', acceptInvite: 'Utwórz konto', returnToLogin: 'Wróć do logowania', manageInvitations: 'Zaproszenia', invitationsSubtitle: 'Twórz jednorazowe linki do rejestracji.', inviteEmailOptional: 'E-mail odbiorcy (opcjonalnie)', expiry: 'Ważność zaproszenia', createInvitation: 'Utwórz zaproszenie', invitationLink: 'Link do zaproszenia', copy: 'Kopiuj', copied: 'Skopiowano link.', inviteCreated: 'Zaproszenie gotowe. Skopiuj link i przekaż go odbiorcy. E-mail jest wysyłany tylko po skonfigurowaniu SMTP.', noInvitations: 'Brak zaproszeń.', invitationStatus: 'Stan', invitationExpires: 'Wygasa', invitationUsed: 'Wykorzystane', invitationRevoked: 'Unieważnione', invitationExpired: 'Wygasłe', invitationActive: 'Aktywne', revokeInvitation: 'Unieważnij', inviteAccepted: 'Konto utworzone. Możesz się zalogować.', invitationFailed: 'Zaproszenie jest nieprawidłowe, wygasłe lub zostało już użyte.', close: 'Zamknij', loading: 'Ładowanie…', emptySearch: 'Brak zadań do pokazania.', deleteConfirm: 'Usunąć to podzadanie?', archiveConfirm: 'Przenieść zadanie do archiwum?', restoreConfirm: 'Przywrócić zadanie z archiwum?', private: 'Prywatne', membersCount: 'członków', registerSuccess: 'Konto utworzone. Witaj!', loginSuccess: 'Witaj ponownie!', task: 'zadanie', viewGroup: 'Zobacz grupę', deleteImageConfirm: 'Usunąć ten załącznik?', forgotPassword: 'Nie pamiętam hasła', resetRequestCopy: 'Podaj adres e-mail konta, a wyślemy jednorazowy link do ustawienia nowego hasła.', resetRequestNoSmtp: 'Samodzielny reset hasła przez e-mail jest wyłączony (brak konfiguracji SMTP). Skontaktuj się z administratorem, aby wygenerował dla Ciebie jednorazowy link resetu.', sendResetLink: 'Wyślij link resetu', resetRequestAccepted: 'Jeśli konto istnieje i ma potwierdzony adres e-mail, wysłaliśmy link do zresetowania hasła.', resetConfirmCopy: 'Ustaw nowe hasło dla swojego konta.', newPassword: 'Nowe hasło', confirmPassword: 'Powtórz nowe hasło', setNewPassword: 'Zapisz nowe hasło', passwordMismatch: 'Hasła muszą być identyczne.', passwordResetSuccess: 'Hasło zostało zmienione. Możesz się zalogować.', passwordResetFailed: 'Link resetu jest nieprawidłowy lub wygasł.', account: 'KONTO', changePassword: 'Zmień hasło', currentPassword: 'Obecne hasło', passwordChanged: 'Hasło zostało zmienione. Zaloguj się ponownie.', adminPasswordResetTitle: 'Reset hasła użytkownika', adminPasswordResetSubtitle: 'Wygeneruj jednorazowy link do zmiany hasła dla istniejącego konta.', userEmail: 'E-mail użytkownika', resetExpiry: 'Ważność linku', createResetLink: 'Wygeneruj link resetu', resetLinkReady: 'Link resetu hasła', resetLinkCreatedCopy: 'Przekaż ten jednorazowy link użytkownikowi. Po użyciu stare sesje zostaną wylogowane.', viewList: 'Lista', viewCalendar: 'Kalendarz', calendarToday: 'Dziś', calendarNoTasks: 'Brak zadań zaplanowanych na ten dzień.', calendarNoDueDate: 'Aktywne bez terminu', legendDue: 'Termin zadania', legendSpan: 'Okno start → termin', legendScheduled: 'Przyszłe / z harmonogramu', legendOverdue: 'Zaległe'
  },
  en: {
    authEyebrow: 'Less chaos, more done', authTitle: 'Your tasks, all in one place.', authCopy: 'Sign in to pick up your plans and teams.', login: 'Sign in', register: 'Create account', username: 'Username', email: 'Email address', password: 'Password', rememberMe: 'Keep me signed in', signIn: 'Sign in', signUp: 'Create account', authFooter: 'A simpler plan for a calmer day.', workspace: 'WORKSPACE', dashboard: 'Overview', activeTasks: 'Active tasks', upcoming: 'Upcoming', overdue: 'Overdue', completed: 'Completed', archive: 'Archive', yourGroups: 'YOUR GROUPS', goodDay: 'Have a good day', newTask: 'New task', today: 'Today', active: 'Active', tasks: 'tasks', groups: 'groups', taskDetails: 'TASK DETAILS', taskName: 'Task name', description: 'Description', group: 'Group', privateTask: 'Private', startDate: 'Start date', dueDate: 'Due date', repeatOptions: 'Repeat (optional)', repeat: 'Repeat', never: 'Never', daily: 'Daily', weekly: 'Weekly', monthly: 'Monthly', everyNDays: 'Every N days', dayOfMonth: 'Day of month', interval: 'Interval in days', dayNumber: 'Day of month (1–31)', countFrom: 'Count from', scheduledDate: 'Scheduled date', completionDate: 'Task completion', missedCycle: 'Missed occurrence', leaveOverdue: 'Leave overdue', spawnNext: 'Create next on refresh', repeatEnd: 'End date', checklist: 'CHECKLIST', subtasks: 'Subtasks', add: 'Add', files: 'FILES', attachments: 'Attachments', imagesOnly: 'PNG, JPG or WebP · up to 10 MB', addImage: 'Add image', cancel: 'Cancel', saveTask: 'Save task', teamSpace: 'TEAM SPACE', createGroup: 'Create group', groupName: 'Group name', create: 'Create', dueToday: 'For today and active', dueTodayCopy: 'Tasks you can work on now.', upcomingShort: 'Coming up', upcomingCopy: 'Tasks planned for later.', seeAll: 'See all', overdueTitle: 'You have overdue tasks', overdueCopy: 'Review them and decide what to do next.', openOverdue: 'View overdue', activeCount: 'Active tasks', overdueCount: 'Overdue tasks', groupCount: 'Your groups', dashboardSubtitle: 'See what matters today and what is coming up.', activeSubtitle: 'Tasks that are ready to work on.', upcomingSubtitle: 'Tasks with a future start date.', overdueSubtitle: 'Tasks past their due date. Complete, edit or archive them manually.', completedSubtitle: 'Your completed tasks.', archivedSubtitle: 'Tasks you moved to the archive.', groupSubtitle: 'Tasks and members in this group.', noActive: 'No active tasks', noActiveCopy: 'Add a task to plan your next step.', noUpcoming: 'Nothing coming up', noUpcomingCopy: 'Scheduled tasks will appear here.', noOverdue: 'You have no overdue tasks', noOverdueCopy: 'Great — everything is under control.', noCompleted: 'No completed tasks yet', noCompletedCopy: 'Completed tasks will appear here.', noArchived: 'Your archive is empty', noArchivedCopy: 'Archived tasks will appear here.', noGroups: 'No groups yet', noGroupsCopy: 'Create a group and invite others.', noGroupTasks: 'No tasks in this group', noGroupTasksCopy: 'Add the first task for this group.', createFirstTask: 'Add your first task', createFirstGroup: 'Create a group', newTaskHint: 'A short, clear task is a good place to start.', editTask: 'Edit task', addTask: 'Add task', saveChanges: 'Save changes', taskCreated: 'Task added.', taskSaved: 'Changes saved.', taskCompleted: 'Task completed.', taskReopened: 'Task reopened.', taskArchived: 'Task moved to the archive.', taskRestored: 'Task restored.', groupCreated: 'Group created.', memberAdded: 'Member added to the group.', groupAlreadyMember: 'This person is already in the group.', userNotFound: 'No user found with that email address.', ownerOnly: 'Only the group owner can add members.', groupMembers: 'Members', addMember: 'Add person by email', roleOwner: 'Owner', roleMember: 'Member', people: 'people', archiveTask: 'Archive', restore: 'Restore', completeTask: 'Mark complete', reopenTask: 'Reopen', edit: 'Edit', delete: 'Delete', deleteAttachment: 'Remove attachment', noAttachments: 'No attachments.', noSubtasks: 'Add small steps to break down this task.', taskGroup: 'Group tasks', todayLabel: 'Today', tomorrow: 'Tomorrow', due: 'Due', starts: 'Starts', noDate: 'No due date', subtaskProgress: 'completed', invalidImage: 'Choose a PNG, JPG or WebP image up to 10 MB.', imageUploaded: 'Image added.', signedOut: 'Signed out.', loginFailed: 'Could not sign in. Check your details and try again.', requestFailed: 'Something went wrong. Please try again.', requiredName: 'Enter a task name.', errorPassword: 'Password must be at least 15 characters.', passwordPolicy: 'At least 15 characters.', registrationAccepted: 'If an account can be created for this address, we will send a verification link. If you already have an account, sign in. If the email does not arrive, submit registration again to request a new link.', emailVerified: 'Email address verified. You can sign in.', emailVerificationFailed: 'This verification link is invalid or has expired.', inviteInstructions: 'This invitation lets you create an account.', acceptInvite: 'Create account', returnToLogin: 'Back to sign in', manageInvitations: 'Invitations', invitationsSubtitle: 'Create one-time account invitation links.', inviteEmailOptional: 'Recipient email (optional)', expiry: 'Invitation lifetime', createInvitation: 'Create invitation', invitationLink: 'Invitation link', copy: 'Copy', copied: 'Link copied.', inviteCreated: 'Invitation is ready. Copy and share the link. Email is sent only when SMTP is configured.', noInvitations: 'No invitations yet.', invitationStatus: 'Status', invitationExpires: 'Expires', invitationUsed: 'Used', invitationRevoked: 'Revoked', invitationExpired: 'Expired', invitationActive: 'Active', revokeInvitation: 'Revoke', inviteAccepted: 'Account created. You can sign in.', invitationFailed: 'This invitation is invalid, expired or already used.', close: 'Close', loading: 'Loading…', emptySearch: 'No tasks to show.', deleteConfirm: 'Delete this subtask?', archiveConfirm: 'Move this task to the archive?', restoreConfirm: 'Restore this task from the archive?', private: 'Private', membersCount: 'members', registerSuccess: 'Account created. Welcome!', loginSuccess: 'Welcome back!', task: 'task', viewGroup: 'View group', deleteImageConfirm: 'Remove this attachment?', forgotPassword: 'Forgot password', resetRequestCopy: 'Enter your account email address and we will send a one-time password reset link.', resetRequestNoSmtp: 'Self-service password reset by email is unavailable because SMTP is not configured. Ask an administrator to generate a one-time reset link for you.', sendResetLink: 'Send reset link', resetRequestAccepted: 'If an account with this verified email exists, we have sent a password reset link.', resetConfirmCopy: 'Set a new password for your account.', newPassword: 'New password', confirmPassword: 'Confirm new password', setNewPassword: 'Save new password', passwordMismatch: 'Passwords do not match.', passwordResetSuccess: 'Password updated. You can sign in.', passwordResetFailed: 'This password reset link is invalid or has expired.', account: 'ACCOUNT', changePassword: 'Change password', currentPassword: 'Current password', passwordChanged: 'Password changed. Please sign in again.', adminPasswordResetTitle: 'User password reset', adminPasswordResetSubtitle: 'Generate a one-time password reset link for an existing account.', userEmail: 'User email', resetExpiry: 'Link lifetime', createResetLink: 'Generate reset link', resetLinkReady: 'Password reset link', resetLinkCreatedCopy: 'Share this one-time link with the user. Existing sessions are revoked once used.', viewList: 'List', viewCalendar: 'Calendar', calendarToday: 'Today', calendarNoTasks: 'No tasks scheduled for this day.', calendarNoDueDate: 'Active without due date', legendDue: 'Due / active date', legendSpan: 'Start → due span', legendScheduled: 'Upcoming / scheduled', legendOverdue: 'Overdue'
  }
};

const state = {
  user: null,
  locale: localStorage.getItem('todoapi_locale') || 'en',
  theme: localStorage.getItem('todoapi_theme') || 'light',
  invitationToken: null,
  resetToken: null,
  passwordResetEmailEnabled: false,
  adminResetLink: null,
  invitationLink: null,
  invitationLinkId: null,
  invitationLinks: {},
  invitations: [],
  view: 'dashboard',
  dashboardMode: localStorage.getItem('todoapi_dashboard_mode') === 'calendar' ? 'calendar' : 'list',
  calendarMonth: new Date().toISOString().slice(0, 7),
  calendarSelectedDate: new Date().toISOString().slice(0, 10),
  groupId: null,
  groups: [],
  active: [],
  open: [],
  scheduledPreviews: [],
  overdue: [],
  completed: [],
  archived: [],
  editingTask: null,
  subtasks: [],
  subtasksByTask: {},
  attachments: [],
  objectUrls: [],
  detailTask: null,
  detailUrls: [],
  toastTimer: null
};

const $ = (selector, root = document) => root.querySelector(selector);
const $$ = (selector, root = document) => [...root.querySelectorAll(selector)];
const t = key => translations[state.locale]?.[key] || translations.pl[key] || key;
const todayISO = () => {
  const date = new Date();
  return `${date.getFullYear()}-${String(date.getMonth() + 1).padStart(2, '0')}-${String(date.getDate()).padStart(2, '0')}`;
};

function escapeHtml(value = '') {
  return String(value).replace(/[&<>"']/g, char => ({ '&': '&amp;', '<': '&lt;', '>': '&gt;', '"': '&quot;', "'": '&#39;' })[char]);
}

function applyPreferences() {
  document.documentElement.dataset.theme = state.theme;
  document.documentElement.lang = state.locale;
  $('#authLanguage').value = state.locale;
  $('#languageSelect').value = state.locale;
  $('#themeToggle').textContent = state.theme === 'dark' ? '☀' : '☾';
  $('#authTheme').textContent = state.theme === 'dark' ? '☀' : '☾';
  $$('[data-i18n]').forEach(node => { node.textContent = t(node.dataset.i18n); });
  document.title = 'UsableTodo';
}

function setTheme(theme) {
  state.theme = theme;
  localStorage.setItem('todoapi_theme', theme);
  applyPreferences();
}

function setLocale(locale) {
  state.locale = locale;
  localStorage.setItem('todoapi_locale', locale);
  applyPreferences();
  if (!$('#appView').hidden) renderCurrentView();
}

function clearSession() {
  state.user = null;
  csrfToken = null;
}

async function refreshCsrfToken() {
  const response = await fetch('/auth/csrf', { credentials: 'same-origin', cache: 'no-store' });
  if (!response.ok) throw new Error(t('requestFailed'));
  const data = await response.json();
  csrfToken = data.requestToken;
  state.passwordResetEmailEnabled = Boolean(data.passwordResetEmailEnabled);
}

async function api(path, options = {}) {
  const { ...requestOptions } = options;
  const headers = new Headers(requestOptions.headers || {});
  const method = (requestOptions.method || 'GET').toUpperCase();
  if (!['GET', 'HEAD', 'OPTIONS', 'TRACE'].includes(method)) {
    if (!csrfToken) await refreshCsrfToken();
    headers.set('X-CSRF-TOKEN', csrfToken);
  }
  if (requestOptions.body && !(requestOptions.body instanceof FormData) && !headers.has('Content-Type')) headers.set('Content-Type', 'application/json');
  const response = await fetch(path, { ...requestOptions, headers, credentials: 'same-origin' });
  if (response.status === 401) {
    clearSession();
    showAuth();
    throw new Error(t('loginFailed'));
  }
  if (!response.ok) {
    const raw = await response.text();
    let message = raw;
    try {
      const problem = JSON.parse(raw);
      message = problem.detail || problem.title || raw;
    } catch { /* Fallback to raw response text */ }
    const error = new Error(message || t('requestFailed'));
    error.status = response.status;
    throw error;
  }
  if (response.status === 204) return null;
  const contentType = response.headers.get('content-type') || '';
  return contentType.includes('application/json') ? response.json() : response;
}

async function fetchAll(path) {
  const items = [];
  let afterId = null;
  do {
    const query = new URLSearchParams({ limit: '100' });
    if (afterId !== null) query.set('afterId', afterId);
    const page = await api(`${path}${path.includes('?') ? '&' : '?'}${query}`);
    items.push(...(page.items || []));
    afterId = page.nextAfterId ?? null;
  } while (afterId !== null);
  return items;
}

function showAuth(message = '') {
  $('#authView').hidden = false;
  $('#appView').hidden = true;
  $('#authForm').hidden = false;
  $('#inviteForm').hidden = true;
  $('#resetRequestForm').hidden = true;
  $('#resetConfirmForm').hidden = true;
  state.invitationToken = null;
  state.resetToken = null;
  $('#authMessage').textContent = message;
}

function showResetRequestForm() {
  $('#authView').hidden = false;
  $('#appView').hidden = true;
  $('#authForm').hidden = true;
  $('#inviteForm').hidden = true;
  $('#resetConfirmForm').hidden = true;
  $('#resetRequestForm').hidden = false;
  $('#resetRequestMessage').textContent = '';
  const enabled = state.passwordResetEmailEnabled;
  $('#resetEmailField').hidden = !enabled;
  $('#resetRequestEmail').required = enabled;
  $('#resetRequestSubmit').hidden = !enabled;
  $('#resetRequestCopy').textContent = enabled ? t('resetRequestCopy') : t('resetRequestNoSmtp');
}

function showResetConfirmForm(token) {
  state.resetToken = token;
  $('#authView').hidden = false;
  $('#appView').hidden = true;
  $('#authForm').hidden = true;
  $('#inviteForm').hidden = true;
  $('#resetRequestForm').hidden = true;
  $('#resetConfirmForm').hidden = false;
  $('#resetConfirmMessage').textContent = '';
}

async function handleResetRequestSubmit(event) {
  event.preventDefault();
  const message = $('#resetRequestMessage');
  message.textContent = '';
  const submit = $('#resetRequestSubmit');
  submit.disabled = true;
  try {
    await api('/auth/password-reset/request', {
      method: 'POST',
      body: JSON.stringify({ Email: $('#resetRequestEmail').value.trim() })
    });
    $('#resetRequestForm').reset();
    message.textContent = t('resetRequestAccepted');
  } catch (error) {
    message.textContent = error.message || t('requestFailed');
  } finally {
    submit.disabled = false;
  }
}

async function handleResetConfirmSubmit(event) {
  event.preventDefault();
  const message = $('#resetConfirmMessage');
  message.textContent = '';
  const newPassword = $('#resetNewPassword').value;
  const confirmPassword = $('#resetConfirmPassword').value;
  if (newPassword.length < 15 || newPassword.length > 128) {
    message.textContent = t('errorPassword');
    return;
  }
  if (newPassword !== confirmPassword) {
    message.textContent = t('passwordMismatch');
    return;
  }
  const submit = $('#resetConfirmSubmit');
  submit.disabled = true;
  try {
    await api('/auth/password-reset/confirm', {
      method: 'POST',
      body: JSON.stringify({ Token: state.resetToken, NewPassword: newPassword })
    });
    $('#resetConfirmForm').reset();
    showAuth(t('passwordResetSuccess'));
  } catch (error) {
    message.textContent = error.message || t('passwordResetFailed');
  } finally {
    submit.disabled = false;
  }
}

function openPasswordDialog() {
  $('#passwordForm').reset();
  $('#passwordMessage').textContent = '';
  $('#passwordDialog').showModal();
}

async function handlePasswordChangeSubmit(event) {
  event.preventDefault();
  const message = $('#passwordMessage');
  message.textContent = '';
  const currentPassword = $('#currentPasswordInput').value;
  const newPassword = $('#newPasswordInput').value;
  const confirmPassword = $('#confirmPasswordInput').value;
  if (newPassword.length < 15 || newPassword.length > 128) {
    message.textContent = t('errorPassword');
    return;
  }
  if (newPassword !== confirmPassword) {
    message.textContent = t('passwordMismatch');
    return;
  }
  const submit = $('#passwordSubmit');
  submit.disabled = true;
  try {
    await api('/auth/password', {
      method: 'POST',
      body: JSON.stringify({ CurrentPassword: currentPassword, NewPassword: newPassword })
    });
    $('#passwordDialog').close();
    clearSession();
    showAuth(t('passwordChanged'));
  } catch (error) {
    message.textContent = error.message || t('requestFailed');
  } finally {
    submit.disabled = false;
  }
}

function showApp() {
  $('#authView').hidden = true;
  $('#appView').hidden = false;
  const user = state.user || { name: 'Todo user', email: '' };
  $('#userName').textContent = user.name;
  $('#userEmail').textContent = user.email;
  $('#userAvatar').textContent = (user.name || 'U').trim().charAt(0).toUpperCase();
  $('#adminInvitationsNav').hidden = !user.isAdmin;
  $('#todayLabel').textContent = new Intl.DateTimeFormat(state.locale === 'pl' ? 'pl-PL' : 'en-US', { weekday: 'long', day: 'numeric', month: 'long' }).format(new Date());
  loadData().catch(error => toast(error.message || t('requestFailed')));
}

async function handleAuthSubmit(event) {
  event.preventDefault();
  const message = $('#authMessage');
  message.textContent = '';
  const payload = { Email: $('#authEmail').value.trim(), Password: $('#authPassword').value };
  $('#authSubmit').disabled = true;
  try {
    const result = await api('/auth/login', { method: 'POST', body: JSON.stringify(payload) });
    await refreshCsrfToken();
    state.user = { name: result.username, email: result.email, isAdmin: result.isAdmin };
    showApp();
  } catch (error) {
    message.textContent = error.message || t('loginFailed');
  } finally { $('#authSubmit').disabled = false; }
}

function showInvitationForm(token) {
  state.invitationToken = token;
  $('#authView').hidden = false;
  $('#appView').hidden = true;
  $('#authForm').hidden = true;
  $('#inviteForm').hidden = false;
  $('#inviteMessage').textContent = '';
}

async function handleInvitationSubmit(event) {
  event.preventDefault();
  const message = $('#inviteMessage');
  message.textContent = '';
  const password = $('#invitePassword').value;
  if (password.length < 15 || password.length > 128) {
    message.textContent = t('errorPassword');
    return;
  }

  const submit = $('#inviteForm button[type="submit"]');
  submit.disabled = true;
  try {
    await api('/auth/invitations/accept', {
      method: 'POST',
      body: JSON.stringify({
        Token: state.invitationToken,
        Username: $('#inviteUsername').value.trim(),
        Email: $('#inviteEmail').value.trim(),
        Password: password
      })
    });
    const email = $('#inviteEmail').value.trim();
    $('#inviteForm').reset();
    showAuth(t('inviteAccepted'));
    $('#authEmail').value = email;
  } catch {
    message.textContent = t('invitationFailed');
  } finally {
    submit.disabled = false;
  }
}

async function loadData() {
  $('#pageContent').innerHTML = `<div class="empty-state"><p>${escapeHtml(t('loading'))}</p></div>`;
  const [groups, open, active, overdue, completed, archived, scheduledPreviews] = await Promise.all([
    api('/todogroups/'), fetchAll('/todoitems/'), fetchAll('/todoitems/active'), fetchAll('/todoitems/overdue'), fetchAll('/todoitems/complete'), fetchAll('/todoitems/archived'), api('/todoitems/scheduled-occurrences')
  ]);
  state.groups = groups;
  state.open = open;
  state.scheduledPreviews = scheduledPreviews;
  state.active = active;
  state.overdue = overdue;
  state.completed = completed;
  state.archived = archived;
  state.subtasksByTask = {};
  renderSidebarGroups();
  $('#overdueCount').textContent = overdue.length;
  $('#overdueCount').hidden = overdue.length === 0;
  renderCurrentView();
}

function groupById(id) { return state.groups.find(group => group.id === Number(id)); }
function colorHue(id) { return (Number(id) * 137.508 + 31) % 360; }
function groupStyle(id) { return `--group-hue:${colorHue(id)}`; }
function groupPill(id) {
  const group = groupById(id);
  if (!group) return `<span class="group-pill" style="--group-hue:255">${escapeHtml(t('private'))}</span>`;
  return `<span class="group-pill" style="${groupStyle(group.id)}"><span>●</span>${escapeHtml(group.name)}</span>`;
}

function renderSidebarGroups() {
  $('#sidebarGroups').innerHTML = state.groups.length ? state.groups.map(group => `<button class="group-nav-link" type="button" data-group-view="${group.id}" title="${escapeHtml(group.name)}"><span class="group-dot" style="${groupStyle(group.id)}"></span><span class="group-label">${escapeHtml(group.name)}</span></button>`).join('') : `<p class="muted" style="padding:0 12px">${escapeHtml(t('noGroups'))}</p>`;
  const taskGroup = $('#taskGroup');
  const selectedGroupId = taskGroup.value;
  taskGroup.innerHTML = `<option value="">${escapeHtml(t('privateTask'))}</option>` + state.groups.map(group => `<option value="${group.id}">${escapeHtml(group.name)}</option>`).join('');
  if ([...taskGroup.options].some(option => option.value === selectedGroupId)) taskGroup.value = selectedGroupId;
}

const viewInfo = {
  dashboard: ['dashboard', 'dashboardSubtitle'], active: ['activeTasks', 'activeSubtitle'], upcoming: ['upcoming', 'upcomingSubtitle'], overdue: ['overdue', 'overdueSubtitle'], completed: ['completed', 'completedSubtitle'], archived: ['archive', 'archivedSubtitle'], groups: ['yourGroups', 'groupSubtitle'], group: ['taskGroup', 'groupSubtitle']
};

function setView(view, groupId = null) {
  if (state.view === 'invitations' && view !== 'invitations') state.invitationLink = null;
  state.view = view;
  state.groupId = groupId ? Number(groupId) : null;
  $$('.nav-link').forEach(button => button.classList.toggle('is-active', button.dataset.view === view));
  $('#sidebar').classList.remove('is-open');
  renderCurrentView();
}

function renderCurrentView() {
  const page = $('#pageContent');
  if (!page || $('#appView').hidden) return;
  if (state.view === 'invitations') { renderInvitationsPage(); return; }
  if (state.view === 'groups') { renderGroupsPage(); return; }
  if (state.view === 'group') { renderGroupTasks(); loadRenderedSubtasks(); return; }
  if (state.view === 'dashboard') { renderDashboard(); loadRenderedSubtasks(); return; }
  const [titleKey, subtitleKey] = viewInfo[state.view] || viewInfo.active;
  const list = state.view === 'active' ? state.active : state.view === 'upcoming' ? getUpcoming() : state.view === 'overdue' ? state.overdue : state.view === 'completed' ? state.completed : state.archived;
  page.innerHTML = `${pageHeading(t(titleKey), t(subtitleKey))}<div class="section-block"><div class="task-list">${state.view === 'upcoming' ? renderUpcomingList(list) : renderTaskList(list, state.view)}</div></div>`;
  loadRenderedSubtasks();
}

async function renderInvitationsPage() {
  const page = $('#pageContent');
  if (!state.user?.isAdmin) { setView('dashboard'); return; }

  page.innerHTML = `<div class="empty-state"><p>${escapeHtml(t('loading'))}</p></div>`;
  try {
    state.invitations = await api('/admin/invitations');
    const now = Date.now();
    const inviteRows = state.invitations.length ? state.invitations.map(invitation => {
      const active = !invitation.usedAtUtc && !invitation.revokedAtUtc &&
        new Date(invitation.expiresAtUtc).getTime() > now;
      const status = invitation.usedAtUtc ? t('invitationUsed') :
        invitation.revokedAtUtc ? t('invitationRevoked') :
          active ? t('invitationActive') : t('invitationExpired');
      const statusClass = invitation.usedAtUtc ? 'is-used' :
        invitation.revokedAtUtc ? 'is-revoked' :
          active ? 'is-active' : 'is-expired';
      const copyButton = state.invitationLinks[invitation.id]
        ? `<button class="button button-soft" type="button" data-copy-invitation="${invitation.id}">${escapeHtml(t('copy'))}</button>` : '';
      return `<article class="invitation-card ${active ? '' : 'is-inactive'}"><div class="invitation-card-main"><div class="invitation-card-head"><strong>${escapeHtml(invitation.email || t('inviteEmailOptional'))}</strong><span class="invitation-status ${statusClass}">${escapeHtml(status)}</span></div><p class="invitation-card-meta">${escapeHtml(t('invitationExpires'))}: ${escapeHtml(new Date(invitation.expiresAtUtc).toLocaleString())}</p></div><div class="invitation-card-actions">${copyButton}${active ? `<button class="button button-ghost invitation-revoke" type="button" data-revoke-invitation="${invitation.id}">${escapeHtml(t('revokeInvitation'))}</button>` : ''}</div></article>`;
    }).join('') : `<p class="muted">${escapeHtml(t('noInvitations'))}</p>`;

    const linkPanel = state.invitationLink ? `<section class="invitation-link-panel"><h2>${escapeHtml(t('invitationLink'))}</h2><p>${escapeHtml(t('inviteCreated'))}</p><div class="inline-create"><input id="createdInvitationLink" type="url" readonly value="${escapeHtml(state.invitationLink)}" /><button class="button button-soft" type="button" data-copy-invitation="${state.invitationLinkId}">${escapeHtml(t('copy'))}</button></div></section>` : '';
    const adminResetPanel = state.adminResetLink ? `<section class="invitation-link-panel"><h2>${escapeHtml(t('resetLinkReady'))}</h2><p>${escapeHtml(t('resetLinkCreatedCopy'))}</p><div class="inline-create"><input id="createdAdminResetLink" type="url" readonly value="${escapeHtml(state.adminResetLink)}" /><button class="button button-soft" type="button" data-copy-admin-reset>${escapeHtml(t('copy'))}</button></div></section>` : '';
    page.innerHTML = `${pageHeading(t('manageInvitations'), t('invitationsSubtitle'))}<section class="section-block invitation-create-card"><form id="createInvitationForm" class="invitation-form"><label class="field"><span>${escapeHtml(t('inviteEmailOptional'))}</span><input name="email" type="email" maxlength="254" /></label><label class="field"><span>${escapeHtml(t('expiry'))}</span><select name="expiresInHours"><option value="24">24 h</option><option value="72" selected>72 h</option><option value="168">7 ${escapeHtml(state.locale === 'pl' ? 'dni' : 'days')}</option></select></label><button class="button button-primary" type="submit">${escapeHtml(t('createInvitation'))}</button></form><p id="invitationError" class="form-message" role="status" aria-live="polite"></p></section>${linkPanel}<section class="section-block"><div class="section-title-row"><h2>${escapeHtml(t('manageInvitations'))}</h2></div><div class="task-list">${inviteRows}</div></section><section class="section-block invitation-create-card"><div class="section-title-row"><div><h2>${escapeHtml(t('adminPasswordResetTitle'))}</h2><p class="muted">${escapeHtml(t('adminPasswordResetSubtitle'))}</p></div></div><form id="adminResetForm" class="invitation-form"><label class="field"><span>${escapeHtml(t('userEmail'))}</span><input name="email" type="email" maxlength="254" required /></label><label class="field"><span>${escapeHtml(t('resetExpiry'))}</span><select name="expiresInHours"><option value="1">1 h</option><option value="6">6 h</option><option value="24" selected>24 h</option></select></label><button class="button button-soft" type="submit">${escapeHtml(t('createResetLink'))}</button></form><p id="adminResetError" class="form-message" role="status" aria-live="polite"></p></section>${adminResetPanel}`;
  } catch (error) {
    page.innerHTML = `${pageHeading(t('manageInvitations'), t('invitationsSubtitle'))}<p class="form-message">${escapeHtml(error.message || t('requestFailed'))}</p>`;
  }
}

async function createInvitation(event) {
  event.preventDefault();
  const form = document.querySelector('#createInvitationForm');
  if (!form) return;
  const message = $('#invitationError');
  message.textContent = '';
  const email = String(form.elements.namedItem('email')?.value || '').trim();
  const expiresInHours = Number(form.elements.namedItem('expiresInHours')?.value);
  const submit = form.querySelector('button[type="submit"]');
  submit.disabled = true;
  try {
    const invitation = await api('/admin/invitations', {
      method: 'POST',
      body: JSON.stringify({ Email: email || null, ExpiresInHours: expiresInHours })
    });
    state.invitationLink = new URL(`/#invite=${encodeURIComponent(invitation.token)}`, location.origin).href;
    state.invitationLinkId = invitation.id;
    state.invitationLinks[invitation.id] = state.invitationLink;
    await renderInvitationsPage();
  } catch (error) {
    message.textContent = error.message || t('requestFailed');
    submit.disabled = false;
  }
}

async function revokeInvitation(id) {
  if (!await askConfirmation(`${t('revokeInvitation')}?`)) return;
  try {
    await api(`/admin/invitations/${id}`, { method: 'DELETE' });
    delete state.invitationLinks[id];
    if (state.invitationLinkId === id) {
      state.invitationLink = null;
      state.invitationLinkId = null;
    }
    await renderInvitationsPage();
  } catch (error) {
    toast(error.message || t('requestFailed'));
  }
}

async function createAdminPasswordReset(event) {
  event.preventDefault();
  const form = document.querySelector('#adminResetForm');
  if (!form) return;
  const message = $('#adminResetError');
  message.textContent = '';
  const email = String(form.elements.namedItem('email')?.value || '').trim();
  const expiresInHours = Number(form.elements.namedItem('expiresInHours')?.value);
  const submit = form.querySelector('button[type="submit"]');
  submit.disabled = true;
  try {
    const reset = await api('/admin/password-resets', {
      method: 'POST',
      body: JSON.stringify({ Email: email, ExpiresInHours: expiresInHours })
    });
    state.adminResetLink = new URL(`/#reset=${encodeURIComponent(reset.token)}`, location.origin).href;
    await renderInvitationsPage();
  } catch (error) {
    message.textContent = error.message || t('requestFailed');
    submit.disabled = false;
  }
}

async function copyAdminResetLink() {
  if (!state.adminResetLink) return;
  try {
    await navigator.clipboard.writeText(state.adminResetLink);
    toast(t('copied'));
  } catch {
    const input = $('#createdAdminResetLink');
    if (input) { input.focus(); input.select(); }
    toast(state.adminResetLink);
  }
}

async function copyInvitationLink(id = state.invitationLinkId) {
  const link = state.invitationLinks[id];
  if (!link) return;
  try {
    await navigator.clipboard.writeText(link);
    toast(t('copied'));
  } catch {
    input.focus();
    input.select();
    toast(input.value);
  }
}

function askConfirmation(message) {
  return new Promise(resolve => {
    const dialog = $('#confirmDialog');
    const form = $('#confirmDialogForm');
    $('#confirmDialogTitle').textContent = state.locale === 'pl' ? 'Potwierdź działanie' : 'Confirm action';
    $('#confirmDialogMessage').textContent = message;
    const finish = value => { dialog.close(); resolve(value); };
    const onSubmit = event => { event.preventDefault(); cleanup(); finish(true); };
    const onCancel = () => { cleanup(); finish(false); };
    const cleanup = () => {
      form.removeEventListener('submit', onSubmit);
      dialog.removeEventListener('cancel', onCancel);
      dialog.querySelectorAll('[data-confirm-cancel]').forEach(button => button.removeEventListener('click', onCancel));
    };
    form.addEventListener('submit', onSubmit);
    dialog.addEventListener('cancel', onCancel, { once: true });
    dialog.querySelectorAll('[data-confirm-cancel]').forEach(button => button.addEventListener('click', onCancel, { once: true }));
    dialog.showModal();
  });
}

function pageHeading(title, subtitle, action = '') {
  return `<div class="page-heading"><div><p class="eyebrow">${escapeHtml(t('workspace'))}</p><h1>${escapeHtml(title)}</h1><p>${escapeHtml(subtitle)}</p></div>${action}</div>`;
}

function getUpcoming() {
  const today = todayISO();
  const tasks = state.open.filter(task => {
    const plannedDate = task.scheduledDate || task.startDate;
    return plannedDate && plannedDate > today;
  });
  const actualInstances = new Set(tasks.map(task => `${task.name}|${task.scheduledDate || task.startDate}`));
  const previews = state.scheduledPreviews
    .filter(item => item.scheduledDate > today && !actualInstances.has(`${item.name}|${item.scheduledDate}`))
    .map(item => ({ ...item, isScheduledPreview: true, startDate: item.scheduledDate }));
  return [...tasks, ...previews].sort((a, b) =>
    (a.scheduledDate || a.startDate).localeCompare(b.scheduledDate || b.startDate));
}

function renderScheduledPreview(item) {
  const badge = state.locale === 'pl' ? 'Z harmonogramu' : 'From schedule';
  return `<article class="task-card scheduled-preview-card" style="${item.todoGroupId ? groupStyle(item.todoGroupId) : ''}"><span class="scheduled-preview-mark" aria-hidden="true">↻</span><div class="task-main"><span class="task-title scheduled-preview-title">${escapeHtml(item.name)}</span>${item.description ? `<p class="task-description">${escapeHtml(item.description)}</p>` : ''}<div class="task-meta"><span class="task-meta-item">◷ ${escapeHtml(state.locale === 'pl' ? 'Termin' : 'Scheduled')}: ${formatTaskDate(item.scheduledDate)}</span>${item.dueDate ? `<span class="task-meta-item">${escapeHtml(t('due'))}: ${formatTaskDate(item.dueDate)}</span>` : ''}${item.todoGroupId ? groupPill(item.todoGroupId) : ''}</div></div><div class="task-actions"><span class="scheduled-preview-badge">${escapeHtml(badge)}</span></div></article>`;
}

function renderUpcomingList(items, limit = Infinity) {
  if (!items.length) return renderTaskList([], 'upcoming', 'noUpcoming');
  return items.slice(0, limit).map(item => item.isScheduledPreview
    ? renderScheduledPreview(item)
    : taskCard(item, 'upcoming')).join('');
}

function addDaysISO(iso, days) {
  const [y, m, d] = iso.split('-').map(Number);
  const dt = new Date(Date.UTC(y, m - 1, d + days));
  return dt.toISOString().slice(0, 10);
}

function shiftMonth(monthIso, delta) {
  const [y, m] = monthIso.split('-').map(Number);
  const dt = new Date(Date.UTC(y, m - 1 + delta, 1));
  return dt.toISOString().slice(0, 7);
}

function buildCalendarModel(monthIso) {
  const [year, month] = monthIso.split('-').map(Number);
  const firstOfMonth = new Date(Date.UTC(year, month - 1, 1));
  const daysInMonth = new Date(Date.UTC(year, month, 0)).getUTCDate();
  const mondayOffset = (firstOfMonth.getUTCDay() + 6) % 7;
  const totalCells = Math.ceil((mondayOffset + daysInMonth) / 7) * 7;
  const gridStartIso = addDaysISO(`${monthIso}-01`, -mondayOffset);
  const gridEndIso = addDaysISO(gridStartIso, totalCells - 1);
  const today = todayISO();

  const byDate = new Map();
  const pushEntry = (iso, entry) => {
    if (iso < gridStartIso || iso > gridEndIso) return;
    if (!byDate.has(iso)) byDate.set(iso, []);
    byDate.get(iso).push(entry);
  };

  const overdueIds = new Set(state.overdue.map(item => item.id));
  const realMap = new Map();
  for (const item of [...state.active, ...state.overdue, ...state.open]) {
    if (!realMap.has(item.id)) realMap.set(item.id, item);
  }
  const actualKeys = new Set(
    state.open.map(item => `${item.name}|${item.scheduledDate || item.startDate || ''}`)
  );
  const previews = state.scheduledPreviews
    .filter(item => item.scheduledDate > today && !actualKeys.has(`${item.name}|${item.scheduledDate}`))
    .map(item => ({ ...item, isScheduledPreview: true, startDate: item.scheduledDate }));

  const unscheduled = [];
  for (const item of [...realMap.values(), ...previews]) {
    const start = item.scheduledDate || item.startDate || null;
    const due = item.dueDate || null;
    if (!start && !due) {
      unscheduled.push(item);
      continue;
    }

    const isScheduled = Boolean(item.isScheduledPreview) || Boolean(start && start > today);
    const isOverdue = overdueIds.has(item.id);

    if (isScheduled && start) {
      pushEntry(start, { item, kind: 'scheduled', role: 'occurrence' });
      if (due && due > start) {
        let cursor = addDaysISO(start, 1);
        const spanEnd = due < gridEndIso ? due : addDaysISO(gridEndIso, 1);
        while (cursor < spanEnd) {
          pushEntry(cursor, { item, kind: 'span', role: 'span' });
          cursor = addDaysISO(cursor, 1);
        }
        pushEntry(due, { item, kind: 'scheduled', role: 'due' });
      }
      continue;
    }

    if (due) {
      pushEntry(due, { item, kind: isOverdue ? 'overdue' : 'due', role: 'due' });
      if (start && start < due) {
        let cursor = start > gridStartIso ? start : gridStartIso;
        const limit = due <= gridEndIso ? due : addDaysISO(gridEndIso, 1);
        while (cursor < limit) {
          pushEntry(cursor, { item, kind: 'span', role: 'span' });
          cursor = addDaysISO(cursor, 1);
        }
      }
    } else if (start) {
      pushEntry(start, { item, kind: isOverdue ? 'overdue' : 'due', role: 'start' });
    }
  }

  const order = { overdue: 0, due: 1, scheduled: 2, span: 3 };
  for (const entries of byDate.values()) {
    entries.sort((a, b) => (order[a.kind] ?? 9) - (order[b.kind] ?? 9));
  }

  return { year, month, gridStartIso, totalCells, byDate, unscheduled };
}

function renderCalendarDashboard() {
  const model = buildCalendarModel(state.calendarMonth);
  const today = todayISO();
  const locale = state.locale === 'pl' ? 'pl-PL' : 'en-US';
  const monthLabel = new Intl.DateTimeFormat(locale, { month: 'long', year: 'numeric', timeZone: 'UTC' })
    .format(new Date(Date.UTC(model.year, model.month - 1, 1)));
  const weekdays = state.locale === 'pl'
    ? ['Pn', 'Wt', 'Śr', 'Cz', 'Pt', 'Sb', 'Nd']
    : ['Mon', 'Tue', 'Wed', 'Thu', 'Fri', 'Sat', 'Sun'];

  const cells = [];
  for (let i = 0; i < model.totalCells; i++) {
    const iso = addDaysISO(model.gridStartIso, i);
    const inMonth = iso.slice(0, 7) === state.calendarMonth;
    const isToday = iso === today;
    const isSelected = iso === state.calendarSelectedDate;
    const dayNum = Number(iso.slice(8, 10));
    const entries = model.byDate.get(iso) || [];
    const pills = entries.slice(0, 3).map(entry => {
      const icon = entry.kind === 'scheduled' ? '↻ ' : entry.kind === 'overdue' ? '! ' : entry.kind === 'span' ? '┄ ' : '';
      const style = entry.item.todoGroupId ? groupStyle(entry.item.todoGroupId) : '';
      return `<span class="cal-pill is-${entry.kind}" style="${style}" title="${escapeHtml(entry.item.name)}">${icon}${escapeHtml(entry.item.name)}</span>`;
    }).join('');
    const more = entries.length > 3 ? `<span class="cal-more">+${entries.length - 3}</span>` : '';
    const dots = entries.slice(0, 5).map(entry => `<span class="cal-dot is-${entry.kind}" style="${entry.item.todoGroupId ? groupStyle(entry.item.todoGroupId) : ''}"></span>`).join('');
    cells.push(`<button type="button" class="cal-day ${inMonth ? '' : 'is-outside'} ${isToday ? 'is-today' : ''} ${isSelected ? 'is-selected' : ''}" data-cal-date="${iso}"><span class="cal-day-num">${dayNum}</span><span class="cal-pills">${pills}${more}</span><span class="cal-dots" aria-hidden="true">${dots}</span></button>`);
  }

  const selectedEntries = model.byDate.get(state.calendarSelectedDate) || [];
  const selectedPrimary = [];
  const selectedSpans = [];
  const seenIds = new Set();
  for (const entry of selectedEntries) {
    const key = entry.item.isScheduledPreview ? `p:${entry.item.name}|${entry.item.scheduledDate}` : `r:${entry.item.id}`;
    if (seenIds.has(key)) continue;
    seenIds.add(key);
    if (entry.kind === 'span') selectedSpans.push(entry);
    else selectedPrimary.push(entry);
  }

  const renderEntryCard = entry => {
    if (entry.item.isScheduledPreview) return renderScheduledPreview(entry.item);
    if (entry.kind === 'overdue') return taskCard(entry.item, 'overdue');
    const planned = entry.item.scheduledDate || entry.item.startDate;
    const isUp = Boolean(planned && planned > today);
    return taskCard(entry.item, isUp ? 'upcoming' : 'active');
  };

  const selectedDateLabel = new Intl.DateTimeFormat(locale, {
    weekday: 'long', day: 'numeric', month: 'long', timeZone: 'UTC'
  }).format(new Date(`${state.calendarSelectedDate}T00:00:00Z`));

  const dayListHtml = [...selectedPrimary, ...selectedSpans].length
    ? `<div class="task-list">${[...selectedPrimary, ...selectedSpans].map(renderEntryCard).join('')}</div>`
    : `<div class="empty-state"><p>${escapeHtml(t('calendarNoTasks'))}</p></div>`;

  const unscheduledHtml = model.unscheduled.length
    ? `<section class="section-block calendar-unscheduled"><div class="section-title-row"><h2>${escapeHtml(t('calendarNoDueDate'))}</h2><span class="muted">${model.unscheduled.length}</span></div><div class="task-list">${model.unscheduled.map(item => item.isScheduledPreview ? renderScheduledPreview(item) : taskCard(item, 'active')).join('')}</div></section>`
    : '';

  return `<section class="calendar-shell"><div class="calendar-toolbar"><div class="calendar-nav"><button type="button" class="button button-soft cal-nav-btn" data-cal-nav="prev" aria-label="Previous month">‹</button><strong class="calendar-month-label">${escapeHtml(monthLabel)}</strong><button type="button" class="button button-soft cal-nav-btn" data-cal-nav="next" aria-label="Next month">›</button></div><button type="button" class="button button-soft" data-cal-nav="today">${escapeHtml(t('calendarToday'))}</button></div><div class="calendar-legend"><span class="legend-item"><span class="legend-swatch is-due"></span>${escapeHtml(t('legendDue'))}</span><span class="legend-item"><span class="legend-swatch is-span"></span>${escapeHtml(t('legendSpan'))}</span><span class="legend-item"><span class="legend-swatch is-scheduled"></span>${escapeHtml(t('legendScheduled'))}</span><span class="legend-item"><span class="legend-swatch is-overdue"></span>${escapeHtml(t('legendOverdue'))}</span></div><div class="calendar-weekdays">${weekdays.map(d => `<span>${d}</span>`).join('')}</div><div class="calendar-grid">${cells.join('')}</div></section><section class="section-block calendar-day-panel"><div class="section-title-row"><h2>${escapeHtml(selectedDateLabel)}</h2>${state.calendarSelectedDate === today ? `<span class="scheduled-preview-badge">${escapeHtml(t('todayLabel'))}</span>` : ''}</div>${dayListHtml}</section>${unscheduledHtml}`;
}

function renderDashboard() {
  const modeSwitch = `<div class="view-switch" role="group" aria-label="Dashboard view"><button type="button" class="view-switch-btn ${state.dashboardMode === 'list' ? 'is-active' : ''}" data-dashboard-mode="list">${escapeHtml(t('viewList'))}</button><button type="button" class="view-switch-btn ${state.dashboardMode === 'calendar' ? 'is-active' : ''}" data-dashboard-mode="calendar">${escapeHtml(t('viewCalendar'))}</button></div>`;
  const todays = state.active.slice().sort((a, b) => {
    if (!a.dueDate) return 1;
    if (!b.dueDate) return -1;
    return a.dueDate.localeCompare(b.dueDate);
  });
  const upcoming = getUpcoming();
  const notice = state.overdue.length ? `<div class="notice"><div class="notice-copy"><span class="notice-icon">!</span><div><strong>${state.overdue.length} ${escapeHtml(t('overdueTitle'))}</strong><span>${escapeHtml(t('overdueCopy'))}</span></div></div><button class="button button-soft" data-go-view="overdue">${escapeHtml(t('openOverdue'))}</button></div>` : '';
  const body = state.dashboardMode === 'calendar'
    ? renderCalendarDashboard()
    : `<div class="content-columns"><div><section class="section-block"><div class="section-title-row"><div><h2>${escapeHtml(t('dueToday'))}</h2><p class="muted">${escapeHtml(t('dueTodayCopy'))}</p></div><button class="text-button" data-go-view="active">${escapeHtml(t('seeAll'))}</button></div><div class="task-list">${renderTaskList(todays.slice(0, 6), 'active', 'noActive')}</div></section><section class="section-block"><div class="section-title-row"><div><h2>${escapeHtml(t('upcomingShort'))}</h2><p class="muted">${escapeHtml(t('upcomingCopy'))}</p></div><button class="text-button" data-go-view="upcoming">${escapeHtml(t('seeAll'))}</button></div><div class="task-list">${renderUpcomingList(upcoming, 5)}</div></section></div><aside><section class="section-block"><div class="section-title-row"><h2>${escapeHtml(t('yourGroups'))}</h2><button class="text-button" data-go-view="groups">${escapeHtml(t('seeAll'))}</button></div>${state.groups.length ? `<div class="task-list">${state.groups.slice(0, 5).map(group => `<button class="group-nav-link" style="${groupStyle(group.id)};min-height:48px;padding:0 12px;border:1px solid var(--line);background:var(--surface)" data-group-view="${group.id}"><span class="group-dot"></span><span class="group-label" style="flex:1">${escapeHtml(group.name)}</span><span class="muted">${group.memberCount} ${escapeHtml(t('people'))}</span></button>`).join('')}</div>` : emptyState('noGroups', 'noGroupsCopy', 'createFirstGroup', 'groups')}</section></aside></div>`;
  $('#pageContent').innerHTML = `${pageHeading(t('dashboard'), t('dashboardSubtitle'), modeSwitch)}<div class="stats-row"><article class="stat-card"><div><p>${escapeHtml(t('activeCount'))}</p><strong data-stat-count="active">${state.active.length}</strong></div><span class="stat-icon">☷</span></article><article class="stat-card stat-danger"><div><p>${escapeHtml(t('overdueCount'))}</p><strong data-stat-count="overdue">${state.overdue.length}</strong></div><span class="stat-icon">!</span></article><article class="stat-card stat-success"><div><p>${escapeHtml(t('groupCount'))}</p><strong>${state.groups.length}</strong></div><span class="stat-icon">◎</span></article></div>${notice}${body}`;
}

function emptyState(titleKey, copyKey, buttonKey, action) {
  const button = buttonKey ? `<button class="button button-soft" ${action === 'groups' ? 'data-new-group' : 'data-new-task'}>${escapeHtml(t(buttonKey))}</button>` : '';
  return `<div class="empty-state"><span class="empty-illustration">✓</span><h3>${escapeHtml(t(titleKey))}</h3><p>${escapeHtml(t(copyKey))}</p>${button ? `<div style="margin-top:15px">${button}</div>` : ''}</div>`;
}

function renderTaskList(tasks, context, emptyKey = null) {
  if (!tasks.length) {
    const keys = emptyKey === 'noUpcoming' ? ['noUpcoming', 'noUpcomingCopy'] : context === 'overdue' ? ['noOverdue', 'noOverdueCopy'] : context === 'completed' ? ['noCompleted', 'noCompletedCopy'] : context === 'archived' ? ['noArchived', 'noArchivedCopy'] : ['noActive', 'noActiveCopy'];
    return emptyState(keys[0], keys[1], context === 'active' ? 'createFirstTask' : null, context);
  }
  return tasks.map(task => taskCard(task, context)).join('');
}

function formatTaskDate(value) {
  if (!value) return '';
  const date = new Date(`${value}T12:00:00`);
  return new Intl.DateTimeFormat(state.locale === 'pl' ? 'pl-PL' : 'en-US', { day: 'numeric', month: 'short' }).format(date);
}

function taskCard(task, context) {
  const completed = Boolean(task.isComplete);
  const isOverdue = context === 'overdue';
  const archived = context === 'archived';
  const hasSubtasks = task.subtasksCount > 0;
  const plannedDate = task.scheduledDate || task.startDate;
  const dateText = task.dueDate ? `${escapeHtml(t('due'))}: ${formatTaskDate(task.dueDate)}` : plannedDate ? `${escapeHtml(t('starts'))}: ${formatTaskDate(plannedDate)}` : t('noDate');
  const subtaskText = task.subtasksCount ? `☑ ${task.completedSubtasksCount}/${task.subtasksCount}` : '';
  let actions = '';
  if (archived) actions = `<button class="task-action" data-task-action="restore" data-id="${task.id}" title="${escapeHtml(t('restore'))}" aria-label="${escapeHtml(t('restore'))}">↶</button>`;
  else actions = `<button class="task-action" data-task-action="edit" data-id="${task.id}" title="${escapeHtml(t('edit'))}" aria-label="${escapeHtml(t('edit'))}">✎</button><button class="task-action danger" data-task-action="archive" data-id="${task.id}" title="${escapeHtml(t('archiveTask'))}" aria-label="${escapeHtml(t('archiveTask'))}">▣</button>`;
  const isUpcoming = context === 'upcoming' || Boolean(plannedDate && plannedDate > todayISO());
  const isFutureFromCompletion = context === 'upcoming' &&
    task.recurrenceAnchorMode === 1 &&
    task.scheduledDate > todayISO();
  const canCheck = !archived && !hasSubtasks && !isUpcoming && !isFutureFromCompletion;
  if (isOverdue && !archived && !hasSubtasks) actions = `<button class="button button-soft" data-task-action="complete-late" data-id="${task.id}">${escapeHtml(state.locale === 'pl' ? 'Zalicz' : 'Complete')}</button>` + actions;
  const leadingControl = canCheck
    ? `<input class="task-check" type="checkbox" data-task-action="complete" data-id="${task.id}" ${completed ? 'checked' : ''} aria-label="${escapeHtml(completed ? t('reopenTask') : t('completeTask'))}" />`
    : isUpcoming
      ? '<span class="task-upcoming-mark" aria-hidden="true">◷</span>'
      : '<span aria-hidden="true"></span>';
  return `<article class="task-card ${completed ? 'is-completed' : ''} ${isOverdue ? 'is-overdue' : ''} ${isUpcoming ? 'is-upcoming' : ''}" data-task-id="${task.id}" data-context="${context}" style="${task.todoGroupId ? groupStyle(task.todoGroupId) : ''}">${leadingControl}<div class="task-main"><button class="task-title" data-task-action="details" data-id="${task.id}">${escapeHtml(task.name)}</button>${task.description ? `<p class="task-description">${escapeHtml(task.description)}</p>` : ''}<div class="task-meta"><span class="task-meta-item">◷ ${dateText}</span>${task.todoGroupId ? groupPill(task.todoGroupId) : ''}${subtaskText ? `<span class="task-meta-item" data-subtask-count="${task.id}">${subtaskText}</span>` : ''}${task.recurrenceType ? `<span class="task-meta-item">↻</span>` : ''}</div></div><div class="task-actions">${actions}</div>${hasSubtasks ? `<div class="card-subtasks" data-card-subtasks="${task.id}"><span class="muted">${escapeHtml(t('loading'))}</span></div>` : ''}</article>`;
}

async function loadRenderedSubtasks() {
  const cards = $$('.task-card[data-task-id]');
  const ids = cards.filter(card => Number(card.querySelector('[data-card-subtasks]')?.dataset.cardSubtasks) > 0).map(card => Number(card.dataset.taskId));
  await Promise.all(ids.map(async id => {
    if (!state.subtasksByTask[id]) {
      try { state.subtasksByTask[id] = await api(`/todoitems/${id}/subtasks/`); }
      catch { state.subtasksByTask[id] = []; }
    }
    const target = $(`[data-card-subtasks="${id}"]`);
    if (target) target.innerHTML = renderCardSubtasks(id, state.subtasksByTask[id]);
  }));
}

function renderCardSubtasks(taskId, subtasks) {
  if (!subtasks.length) return '';
  const archived = state.archived.some(task => task.id === taskId);
  const upcoming = getUpcoming().some(task => task.id === taskId);
  return subtasks.map(item => `<label class="card-subtask ${item.isCompleted ? 'is-done' : ''}"><input type="checkbox" data-card-subtask="${item.id}" data-task-id="${taskId}" ${item.isCompleted ? 'checked' : ''} ${archived || upcoming ? 'disabled' : ''} /><span>${escapeHtml(item.title)}</span></label>`).join('');
}

function renderDetailSubtasks(taskId, subtasks) {
  if (!subtasks.length) return `<p class="muted">${escapeHtml(t('noSubtasks'))}</p>`;
  const archived = state.archived.some(task => task.id === taskId);
  const upcoming = getUpcoming().some(task => task.id === taskId);
  const done = subtasks.filter(item => item.isCompleted).length;
  $('#detailSubtaskProgress').textContent = `${done}/${subtasks.length} ${t('subtaskProgress')}`;
  return subtasks.map(item => `<label class="subtask-row ${item.isCompleted ? 'is-done' : ''}"><input type="checkbox" data-detail-subtask="${item.id}" data-task-id="${taskId}" ${item.isCompleted ? 'checked' : ''} ${archived || upcoming ? 'disabled' : ''} /><span class="subtask-title">${escapeHtml(item.title)}</span></label>`).join('');
}

async function showTaskDetails(task) {
  state.detailTask = task;
  state.detailUrls.forEach(url => URL.revokeObjectURL(url));
  state.detailUrls = [];
  $('#detailTitle').textContent = task.name;
  $('#detailDescription').textContent = task.description || '';
  $('#detailDescription').hidden = !task.description;
  $('#detailMeta').innerHTML = `${task.todoGroupId ? groupPill(task.todoGroupId) : `<span class="detail-meta-item">${escapeHtml(t('private'))}</span>`}${task.startDate ? `<span class="detail-meta-item">${escapeHtml(t('starts'))}: ${formatTaskDate(task.startDate)}</span>` : ''}${task.dueDate ? `<span class="detail-meta-item">${escapeHtml(t('due'))}: ${formatTaskDate(task.dueDate)}</span>` : ''}${task.recurrenceType ? `<span class="detail-meta-item">↻ ${escapeHtml(t('repeat'))}</span>` : ''}`;
  $('#detailSubtasks').innerHTML = `<p class="muted">${escapeHtml(t('loading'))}</p>`;
  $('#detailSubtaskProgress').textContent = '';
  $('#detailAttachments').innerHTML = `<p class="muted">${escapeHtml(t('loading'))}</p>`;
  $('#editFromDetails').hidden = state.archived.some(item => item.id === task.id);
  $('#detailDialog').showModal();
  try {
    const [subtasks, attachments] = await Promise.all([api(`/todoitems/${task.id}/subtasks/`), api(`/todoitems/${task.id}/attachments/`)]);
    state.subtasksByTask[task.id] = subtasks;
    $('#detailSubtasks').innerHTML = renderDetailSubtasks(task.id, subtasks);
    const cards = $$(`[data-card-subtasks="${task.id}"]`);
    cards.forEach(card => { card.innerHTML = renderCardSubtasks(task.id, subtasks); });
    if (!attachments.length) { $('#detailAttachments').innerHTML = `<p class="muted">${escapeHtml(t('noAttachments'))}</p>`; return; }
    $('#detailAttachments').innerHTML = attachments.map(item => `<div class="detail-attachment" data-detail-attachment="${item.id}"><span class="detail-image-slot"></span><span>${escapeHtml(item.fileName)}</span></div>`).join('');
    await Promise.all(attachments.map(async item => {
      try {
        const response = await api(`/todoitems/${task.id}/attachments/${item.id}`);
        const url = URL.createObjectURL(await response.blob());
        state.detailUrls.push(url);
        const slot = $(`[data-detail-attachment="${item.id}"] .detail-image-slot`);
        if (slot) slot.innerHTML = `<a href="${url}" target="_blank" rel="noopener"><img src="${url}" alt="${escapeHtml(item.fileName)}" /></a>`;
      } catch { /* The attachment name remains visible if its preview fails. */ }
    }));
  } catch (error) {
    $('#detailSubtasks').innerHTML = `<p class="form-message">${escapeHtml(error.message || t('requestFailed'))}</p>`;
    $('#detailAttachments').innerHTML = '';
  }
}

function renderGroupsPage() {
  const action = `<button class="button button-primary" data-new-group>＋ ${escapeHtml(t('createGroup'))}</button>`;
  if (!state.groups.length) {
    $('#pageContent').innerHTML = `${pageHeading(t('yourGroups'), t('groupSubtitle'), action)}${emptyState('noGroups', 'noGroupsCopy', 'createFirstGroup', 'groups')}`;
    return;
  }
  $('#pageContent').innerHTML = `${pageHeading(t('yourGroups'), t('groupSubtitle'), action)}<div class="group-grid">${state.groups.map(group => `<article class="group-card" style="${groupStyle(group.id)}"><div class="group-card-top"><span class="group-color-block">◎</span><span class="muted">${group.memberCount} ${escapeHtml(t('people'))}</span></div><h3>${escapeHtml(group.name)}</h3><p>${group.yourRole === 1 ? escapeHtml(t('roleOwner')) : escapeHtml(t('roleMember'))}</p><button class="button button-soft" data-group-details="${group.id}">${escapeHtml(t('viewGroup'))}</button><div id="groupDetail-${group.id}" class="group-detail" hidden></div></article>`).join('')}</div>`;
}

function renderGroupTasks() {
  const group = groupById(state.groupId);
  if (!group) { setView('groups'); return; }
  const tasks = [...state.active, ...state.open.filter(task => !state.active.some(active => active.id === task.id)), ...state.overdue].filter(task => task.todoGroupId === group.id);
  const action = `<button class="button button-primary" data-new-task data-group-default="${group.id}">＋ ${escapeHtml(t('newTask'))}</button>`;
  $('#pageContent').innerHTML = `${pageHeading(group.name, t('groupSubtitle'), action)}<section class="section-block"><div class="section-title-row"><h2>${escapeHtml(t('taskGroup'))}</h2><span class="muted">${tasks.length} ${escapeHtml(t('tasks'))}</span></div><div class="task-list">${renderTaskList(tasks, 'active')}</div></section>`;
}

async function showGroupDetails(groupId) {
  const target = $(`#groupDetail-${groupId}`);
  if (!target) return;
  if (!target.hidden) { target.hidden = true; return; }
  target.hidden = false;
  target.innerHTML = `<p class="muted">${escapeHtml(t('loading'))}</p>`;
  try {
    const details = await api(`/todogroups/${groupId}`);
    const group = groupById(groupId);
    const owner = group?.yourRole === 1;
    target.innerHTML = `<div class="section-title-row"><h3>${escapeHtml(t('groupMembers'))}</h3><span class="muted">${details.members.length}</span></div><div class="member-list">${details.members.map(member => `<div class="member-row"><span class="member-initial">${escapeHtml(member.userName.charAt(0).toUpperCase())}</span><span>${escapeHtml(member.userName)}<small>${escapeHtml(member.email)} · ${member.role === 1 ? escapeHtml(t('roleOwner')) : escapeHtml(t('roleMember'))}</small></span></div>`).join('')}</div>${owner ? `<form class="add-member-form inline-create" data-add-member="${groupId}"><input type="email" name="email" required placeholder="${escapeHtml(t('addMember'))}" aria-label="${escapeHtml(t('addMember'))}" /><button class="button button-soft" type="submit">${escapeHtml(t('add'))}</button></form><p class="form-message" data-group-message="${groupId}"></p>` : ''}`;
  } catch (error) { target.innerHTML = `<p class="form-message">${escapeHtml(error.message)}</p>`; }
}

function openTaskDialog(task = null) {
  state.editingTask = task;
  $('#taskMessage').textContent = '';
  $('#taskModalTitle').textContent = task ? t('editTask') : t('newTask');
  $('#taskEyebrow').textContent = t('taskDetails');
  $('#saveTaskButton').textContent = task ? t('saveChanges') : t('saveTask');
  $('#taskName').value = task?.name || '';
  $('#taskDescription').value = task?.description || '';
  $('#taskGroup').value = task?.todoGroupId ? String(task.todoGroupId) : '';
  $('#taskStart').value = task?.startDate || '';
  $('#taskDue').value = task?.dueDate || '';
  $('#taskRecurrence').value = String(task?.recurrenceType || 0);
  $('#taskInterval').value = task?.recurrenceInterval || 2;
  $('#taskDay').value = task?.recurrenceDayOfMonth || 1;
  $('#taskAnchor').value = String(task?.recurrenceAnchorMode ?? 0);
  $('#taskOverdueBehavior').value = String(task?.overdueBehavior ?? 0);
  $('#taskRecurrenceEnd').value = task?.recurrenceEndDate || '';
  $('#taskExtras').hidden = !task;
  configureRecurrenceFields(false);
  if (task) loadTaskExtras(task.id);
  else { state.subtasks = []; state.attachments = []; $('#subtaskList').innerHTML = ''; $('#attachmentList').innerHTML = ''; }
  $('#taskDialog').showModal();
  $('#taskName').focus();
}

function configureRecurrenceFields(applyDefaults = false) {
  const type = Number($('#taskRecurrence').value);
  $('#intervalWrap').hidden = type !== 4;
  $('#dayWrap').hidden = type !== 5;
  if (applyDefaults && type) {
    const [anchor, overdue] = recurrenceDefaults(type);
    $('#taskAnchor').value = String(anchor);
    $('#taskOverdueBehavior').value = String(overdue);
  }
}

function recurrenceDefaults(type) {
  const values = { 1: [0, 1], 2: [0, 1], 3: [0, 0], 4: [1, 0], 5: [0, 0] };
  return values[type] || [0, 0];
}

async function saveTask(event) {
  event.preventDefault();
  const name = $('#taskName').value.trim();
  if (!name) { $('#taskMessage').textContent = t('requiredName'); return; }
  const recurrenceType = Number($('#taskRecurrence').value);
  const [defaultAnchor, defaultOverdue] = recurrenceDefaults(recurrenceType);
  const payload = {
    Name: name,
    IsComplete: Boolean(state.editingTask?.isComplete),
    TodoGroupId: $('#taskGroup').value ? Number($('#taskGroup').value) : null,
    StartDate: $('#taskStart').value || null,
    DueDate: $('#taskDue').value || null,
    Description: $('#taskDescription').value.trim() || null,
    RecurrenceType: recurrenceType,
    RecurrenceAnchorMode: recurrenceType ? Number($('#taskAnchor').value || defaultAnchor) : null,
    OverdueBehavior: recurrenceType ? Number($('#taskOverdueBehavior').value || defaultOverdue) : null,
    RecurrenceInterval: recurrenceType === 4 ? Number($('#taskInterval').value) : null,
    RecurrenceDayOfMonth: recurrenceType === 5 ? Number($('#taskDay').value) : null,
    RecurrenceEndDate: $('#taskRecurrenceEnd').value || null
  };
  $('#saveTaskButton').disabled = true;
  try {
    if (state.editingTask) await api(`/todoitems/${state.editingTask.id}`, { method: 'PUT', body: JSON.stringify(payload) });
    else await api('/todoitems/', { method: 'POST', body: JSON.stringify(payload) });
    const editing = Boolean(state.editingTask);
    $('#taskDialog').close();
    await loadData();
    toast(editing ? t('taskSaved') : t('taskCreated'));
  } catch (error) { $('#taskMessage').textContent = error.message || t('requestFailed'); }
  finally { $('#saveTaskButton').disabled = false; }
}

async function loadTaskExtras(taskId) {
  state.subtasks = [];
  state.attachments = [];
  $('#subtaskList').innerHTML = `<p class="muted">${escapeHtml(t('loading'))}</p>`;
  $('#attachmentList').innerHTML = '';
  try {
    const [subtasks, attachments] = await Promise.all([api(`/todoitems/${taskId}/subtasks/`), api(`/todoitems/${taskId}/attachments/`)]);
    state.subtasks = subtasks;
    state.attachments = attachments;
    renderSubtasks();
    await renderAttachments();
  } catch (error) { $('#taskMessage').textContent = error.message || t('requestFailed'); }
}

function renderSubtasks() {
  const complete = state.subtasks.filter(item => item.isCompleted).length;
  $('#subtaskProgress').textContent = `${complete}/${state.subtasks.length} ${t('subtaskProgress')}`;
  $('#subtaskList').innerHTML = state.subtasks.length ? state.subtasks.map(item => `<div class="subtask-row ${item.isCompleted ? 'is-done' : ''}"><input type="checkbox" data-subtask-toggle="${item.id}" ${item.isCompleted ? 'checked' : ''} aria-label="${escapeHtml(item.title)}" /><span class="subtask-title">${escapeHtml(item.title)}</span><button class="task-action danger" type="button" data-subtask-delete="${item.id}" aria-label="${escapeHtml(t('delete'))}">×</button></div>`).join('') : `<p class="muted">${escapeHtml(t('noSubtasks'))}</p>`;
}

async function renderAttachments() {
  state.objectUrls.forEach(url => URL.revokeObjectURL(url));
  state.objectUrls = [];
  const list = $('#attachmentList');
  if (!state.attachments.length) { list.innerHTML = `<p class="muted">${escapeHtml(t('noAttachments'))}</p>`; return; }
  list.innerHTML = state.attachments.map(item => `<div class="attachment-card" data-attachment-card="${item.id}"><span class="attachment-thumb"></span><span class="attachment-name">${escapeHtml(item.fileName)}<small class="attachment-size">${formatBytes(item.sizeBytes)}</small></span><button class="task-action danger" type="button" data-attachment-delete="${item.id}" aria-label="${escapeHtml(t('deleteAttachment'))}">×</button></div>`).join('');
  await Promise.all(state.attachments.map(async item => {
    try {
      const response = await api(`/todoitems/${state.editingTask.id}/attachments/${item.id}`);
      const blob = await response.blob();
      const url = URL.createObjectURL(blob);
      state.objectUrls.push(url);
      const container = $(`[data-attachment-card="${item.id}"] .attachment-thumb`);
      if (container) { container.innerHTML = `<img class="attachment-thumb" alt="${escapeHtml(item.fileName)}" src="${url}" />`; }
    } catch { /* Keep filename visible if the preview cannot be loaded. */ }
  }));
}

function formatBytes(bytes) {
  return bytes < 1024 * 1024 ? `${Math.max(1, Math.round(bytes / 1024))} KB` : `${(bytes / (1024 * 1024)).toFixed(1)} MB`;
}

async function addSubtask() {
  const title = $('#subtaskInput').value.trim();
  if (!title || !state.editingTask) return;
  try {
    const created = await api(`/todoitems/${state.editingTask.id}/subtasks/`, { method: 'POST', body: JSON.stringify({ Title: title }) });
    state.subtasks.push(created);
    $('#subtaskInput').value = '';
    renderSubtasks();
    await loadData();
  } catch (error) { toast(error.message || t('requestFailed')); }
}

async function toggleSubtask(taskId, id, isCompleted) {
  const previousTask = [...state.active, ...state.open, ...state.overdue, ...state.completed, ...state.archived].find(item => item.id === taskId);
  const wasOverdue = state.overdue.some(item => item.id === taskId);
  const wasActive = state.active.some(item => item.id === taskId);
  const wasUpcoming = state.open.some(item => item.id === taskId) && !wasActive;
  const wasArchived = state.archived.some(item => item.id === taskId);
  try {
    await api(`/todoitems/${taskId}/subtasks/${id}`, { method: 'PATCH', body: JSON.stringify({ IsCompleted: isCompleted }) });
    const [subtasks, updatedTask] = await Promise.all([
      api(`/todoitems/${taskId}/subtasks/`),
      api(`/todoitems/${taskId}`)
    ]);
    state.subtasksByTask[taskId] = subtasks;
    updateTaskCollections(updatedTask, { wasOverdue, wasActive, wasUpcoming, wasArchived });
    if (state.editingTask?.id === taskId) {
      state.editingTask = updatedTask;
      state.subtasks = subtasks;
      renderSubtasks();
    }
    if (state.detailTask?.id === taskId && $('#detailDialog').open) {
      state.detailTask = updatedTask;
      $('#detailSubtasks').innerHTML = renderDetailSubtasks(taskId, subtasks);
    }
    updateTaskCard(taskId, updatedTask, subtasks);
    updateDashboardCounts();
    if (previousTask?.isComplete !== updatedTask.isComplete) toast(t(updatedTask.isComplete ? 'taskCompleted' : 'taskReopened'));
  } catch (error) {
    toast(error.message || t('requestFailed'));
    if (state.editingTask?.id === taskId) await loadTaskExtras(taskId);
    else if (state.detailTask?.id === taskId) await showTaskDetails(state.detailTask);
  }
}

function updateTaskCollections(task, previous) {
  const id = task.id;
  for (const key of ['active', 'open', 'overdue', 'completed', 'archived'])
    state[key] = state[key].filter(item => item.id !== id);
  if (previous.wasArchived || task.archivedAtUtc) { state.archived.push(task); return; }
  if (task.isComplete) { state.completed.push(task); return; }
  if (previous.wasOverdue || (!previous.wasActive && !previous.wasUpcoming && task.dueDate && task.dueDate < todayISO())) {
    state.overdue.push(task);
    return;
  }
  state.open.push(task);
  const isUpcoming = previous.wasUpcoming || (!previous.wasActive && task.startDate && task.startDate > todayISO());
  if (!isUpcoming) state.active.push(task);
}

function currentViewTasks() {
  if (state.view === 'dashboard') return [...state.active, ...getUpcoming()];
  if (state.view === 'active') return state.active;
  if (state.view === 'upcoming') return getUpcoming();
  if (state.view === 'overdue') return state.overdue;
  if (state.view === 'completed') return state.completed;
  if (state.view === 'archived') return state.archived;
  if (state.view === 'group') return [...state.active, ...state.open, ...state.overdue].filter(item => item.todoGroupId === state.groupId);
  return [];
}

function updateTaskCard(taskId, task, subtasks) {
  const card = $(`.task-card[data-task-id="${taskId}"]`);
  if (!card) return;
  if (!currentViewTasks().some(item => item.id === taskId)) {
    const list = card.closest('.task-list');
    const context = card.dataset.context;
    card.remove();
    if (list && !list.querySelector('.task-card')) {
      const emptyKey = context === 'upcoming' ? 'noUpcoming' : null;
      list.innerHTML = renderTaskList([], context, emptyKey);
    }
    return;
  }
  card.classList.toggle('is-completed', Boolean(task.isComplete));
  const count = $(`[data-subtask-count="${taskId}"]`);
  if (count) count.textContent = `☑ ${task.completedSubtasksCount}/${task.subtasksCount}`;
  const checklist = $(`[data-card-subtasks="${taskId}"]`);
  if (checklist) checklist.innerHTML = renderCardSubtasks(taskId, subtasks);
}

function updateDashboardCounts() {
  const activeCount = $('[data-stat-count="active"]');
  const overdueCount = $('[data-stat-count="overdue"]');
  const navCount = $('#overdueCount');
  if (activeCount) activeCount.textContent = state.active.length;
  if (overdueCount) overdueCount.textContent = state.overdue.length;
  if (navCount) {
    navCount.textContent = state.overdue.length;
    navCount.hidden = state.overdue.length === 0;
  }
}

async function deleteSubtask(id) {
  if (!await askConfirmation(t('deleteConfirm'))) return;
  try {
    await api(`/todoitems/${state.editingTask.id}/subtasks/${id}`, { method: 'DELETE' });
    state.subtasks = state.subtasks.filter(item => item.id !== id);
    renderSubtasks();
    await loadData();
  } catch (error) { toast(error.message || t('requestFailed')); }
}

async function uploadAttachments(files) {
  if (!state.editingTask) return;
  const allowed = ['image/png', 'image/jpeg', 'image/webp'];
  if ([...files].some(file => !allowed.includes(file.type) || file.size > 10 * 1024 * 1024)) { toast(t('invalidImage')); return; }
  try {
    for (const file of files) {
      const data = new FormData();
      data.append('file', file);
      await api(`/todoitems/${state.editingTask.id}/attachments/`, { method: 'POST', body: data });
    }
    state.attachments = await api(`/todoitems/${state.editingTask.id}/attachments/`);
    await renderAttachments();
    toast(t('imageUploaded'));
  } catch (error) { toast(error.message || t('requestFailed')); }
  finally { $('#attachmentInput').value = ''; }
}

async function deleteAttachment(id) {
  if (!await askConfirmation(t('deleteImageConfirm'))) return;
  try {
    await api(`/todoitems/${state.editingTask.id}/attachments/${id}`, { method: 'DELETE' });
    state.attachments = state.attachments.filter(item => item.id !== id);
    await renderAttachments();
  } catch (error) { toast(error.message || t('requestFailed')); }
}

async function taskAction(action, id, checked = null) {
  const task = [...state.active, ...state.open, ...state.overdue, ...state.completed, ...state.archived].find(item => item.id === Number(id));
  if (!task) return;
  try {
    if (action === 'complete-late') {
      const dialog = $('#completionDateDialog');
      $('#completionDateTitle').textContent = task.name;
      $('#completionDateLabel').textContent = state.locale === 'pl' ? 'Data zaliczenia' : 'Completion date';
      $('#completionDateInput').value = todayISO();
      $('#completionDateMessage').textContent = '';
      dialog.dataset.taskId = String(id);
      dialog.showModal();
      return;
    }
    if (action === 'details') { await showTaskDetails(task); return; }
    if (action === 'edit') { openTaskDialog(task); return; }
    if (action === 'complete') {
      await api(`/todoitems/${id}`, { method: 'PATCH', body: JSON.stringify({ IsComplete: Boolean(checked) }) });
      toast(checked ? t('taskCompleted') : t('taskReopened'));
    } else if (action === 'archive') {
      if (!await askConfirmation(t('archiveConfirm'))) return;
      await api(`/todoitems/${id}`, { method: 'DELETE' });
      toast(t('taskArchived'));
    } else if (action === 'restore') {
      await api(`/todoitems/${id}/restore`, { method: 'POST' });
      toast(t('taskRestored'));
    }
    await loadData();
  } catch (error) { toast(error.message || t('requestFailed')); await loadData(); }
}

async function submitCompletionDate(event) {
  event.preventDefault();
  const dateInput = $('#completionDateInput');
  if (!dateInput.value || !dateInput.checkValidity()) {
    $('#completionDateMessage').textContent = state.locale === 'pl' ? 'Wybierz prawidłową datę.' : 'Choose a valid date.';
    return;
  }
  $('#completionDateMessage').textContent = '';
  const dialog = $('#completionDateDialog');
  const taskId = Number(dialog.dataset.taskId);
  const submit = dialog.querySelector('button[type="submit"]');
  submit.disabled = true;
  try {
    await api(`/todoitems/${taskId}`, { method: 'PATCH', body: JSON.stringify({ IsComplete: true, CompletedOn: dateInput.value }) });
    dialog.close();
    await loadData();
    toast(t('taskCompleted'));
  } catch (error) {
    $('#completionDateMessage').textContent = error.message || t('requestFailed');
  } finally { submit.disabled = false; }
}

function openGroupDialog() {
  $('#groupMessage').textContent = '';
  $('#groupNameInput').value = '';
  $('#groupDialog').showModal();
  $('#groupNameInput').focus();
}

async function saveGroup(event) {
  event.preventDefault();
  try {
    await api('/todogroups/', { method: 'POST', body: JSON.stringify({ Name: $('#groupNameInput').value.trim() }) });
    $('#groupDialog').close();
    await loadData();
    setView('groups');
    toast(t('groupCreated'));
  } catch (error) { $('#groupMessage').textContent = error.message || t('requestFailed'); }
}

async function addMember(event) {
  event.preventDefault();
  const form = event.target;
  const groupId = form.dataset.addMember;
  const message = $(`[data-group-message="${groupId}"]`);
  const email = new FormData(form).get('email');
  message.textContent = '';
  try {
    await api(`/todogroups/${groupId}/members`, { method: 'POST', body: JSON.stringify({ Email: email }) });
    message.textContent = t('memberAdded');
    await loadData();
    await showGroupDetails(Number(groupId));
  } catch (error) {
    const text = error.message || t('requestFailed');
    message.textContent = text.includes('already') || text.includes('Already')
      ? t('groupAlreadyMember')
      : text.includes('User not found')
        ? t('userNotFound')
        : error.status === 403 || text.includes('403')
          ? t('ownerOnly')
          : text;
  }
}

function toast(message) {
  const node = $('#toast');
  node.textContent = message;
  node.classList.add('is-visible');
  clearTimeout(state.toastTimer);
  state.toastTimer = setTimeout(() => node.classList.remove('is-visible'), 2600);
}

async function logout() {
  try { await api('/auth/logout', { method: 'POST' }); }
  catch (error) { toast(error.message || t('requestFailed')); return; }
  clearSession();
  $('#sidebar').classList.remove('is-open');
  showAuth(t('signedOut'));
}

function bindEvents() {
  $('#authForm').addEventListener('submit', handleAuthSubmit);
  $('#inviteForm').addEventListener('submit', handleInvitationSubmit);
  $('#forgotPasswordButton').addEventListener('click', showResetRequestForm);
  $('#resetRequestForm').addEventListener('submit', handleResetRequestSubmit);
  $('#resetConfirmForm').addEventListener('submit', handleResetConfirmSubmit);
  $('#returnToLogin').addEventListener('click', () => showAuth());
  $('#returnFromResetRequest').addEventListener('click', () => showAuth());
  $('#returnFromResetConfirm').addEventListener('click', () => showAuth());
  $('#openPasswordModal').addEventListener('click', openPasswordDialog);
  $('#passwordForm').addEventListener('submit', handlePasswordChangeSubmit);
  $('#authLanguage').addEventListener('change', event => setLocale(event.target.value));
  $('#languageSelect').addEventListener('change', event => setLocale(event.target.value));
  $('#authTheme').addEventListener('click', () => setTheme(state.theme === 'dark' ? 'light' : 'dark'));
  $('#themeToggle').addEventListener('click', () => setTheme(state.theme === 'dark' ? 'light' : 'dark'));
  $('#logoutButton').addEventListener('click', logout);
  $('#mobileMenu').addEventListener('click', () => $('#sidebar').classList.toggle('is-open'));
  $('#topAddTask').addEventListener('click', () => openTaskDialog());
  $('#addGroupShortcut').addEventListener('click', openGroupDialog);
  $('#groupForm').addEventListener('submit', saveGroup);
  $('#completionDateForm').addEventListener('submit', submitCompletionDate);
  $('#taskForm').addEventListener('submit', saveTask);
  $('#taskRecurrence').addEventListener('change', () => configureRecurrenceFields(true));
  $('#addSubtaskButton').addEventListener('click', addSubtask);
  $('#subtaskInput').addEventListener('keydown', event => { if (event.key === 'Enter') { event.preventDefault(); addSubtask(); } });
  $('#attachmentInput').addEventListener('change', event => uploadAttachments(event.target.files));
  document.addEventListener('click', event => {
    const close = event.target.closest('[data-close-dialog]');
    if (close) { document.getElementById(close.dataset.closeDialog).close(); return; }
    const nav = event.target.closest('[data-view]');
    if (nav) { setView(nav.dataset.view); return; }
    const groupNav = event.target.closest('[data-group-view]');
    if (groupNav) { setView('group', groupNav.dataset.groupView); return; }
    const task = event.target.closest('[data-task-action]');
    if (task) { taskAction(task.dataset.taskAction, task.dataset.id, task.type === 'checkbox' ? task.checked : null); return; }
    const taskCard = event.target.closest('.task-card[data-task-id]');
    if (taskCard && !event.target.closest('button, input, .card-subtask')) { taskAction('details', taskCard.dataset.taskId); return; }
    const view = event.target.closest('[data-go-view]');
    if (view) { setView(view.dataset.goView); return; }
    const addTask = event.target.closest('[data-new-task]');
    if (addTask) { openTaskDialog(); if (addTask.dataset.groupDefault) $('#taskGroup').value = addTask.dataset.groupDefault; return; }
    if (event.target.closest('[data-new-group]')) { openGroupDialog(); return; }
    const groupDetails = event.target.closest('[data-group-details]');
    if (groupDetails) showGroupDetails(Number(groupDetails.dataset.groupDetails));
    const revokeInvite = event.target.closest('[data-revoke-invitation]');
    if (revokeInvite) { revokeInvitation(Number(revokeInvite.dataset.revokeInvitation)); return; }
    const copyInvite = event.target.closest('[data-copy-invitation]');
    if (copyInvite) { copyInvitationLink(Number(copyInvite.dataset.copyInvitation)); return; }
    if (event.target.closest('[data-copy-admin-reset]')) { copyAdminResetLink(); return; }
    const dashMode = event.target.closest('[data-dashboard-mode]');
    if (dashMode) {
      state.dashboardMode = dashMode.dataset.dashboardMode === 'calendar' ? 'calendar' : 'list';
      localStorage.setItem('todoapi_dashboard_mode', state.dashboardMode);
      renderDashboard();
      loadRenderedSubtasks();
      return;
    }
    const calNav = event.target.closest('[data-cal-nav]');
    if (calNav) {
      const dir = calNav.dataset.calNav;
      if (dir === 'today') {
        const today = todayISO();
        state.calendarMonth = today.slice(0, 7);
        state.calendarSelectedDate = today;
      } else {
        state.calendarMonth = shiftMonth(state.calendarMonth, dir === 'next' ? 1 : -1);
      }
      renderDashboard();
      loadRenderedSubtasks();
      return;
    }
    const calDate = event.target.closest('[data-cal-date]');
    if (calDate) {
      state.calendarSelectedDate = calDate.dataset.calDate;
      if (state.calendarSelectedDate.slice(0, 7) !== state.calendarMonth) {
        state.calendarMonth = state.calendarSelectedDate.slice(0, 7);
      }
      renderDashboard();
      loadRenderedSubtasks();
    }
  });
  document.addEventListener('submit', event => {
    if (event.target.matches('[data-add-member]')) addMember(event);
    if (event.target.matches('#createInvitationForm')) createInvitation(event);
    if (event.target.matches('#adminResetForm')) createAdminPasswordReset(event);
  });
  document.addEventListener('change', event => {
    const checkbox = event.target.closest('[data-subtask-toggle], [data-card-subtask], [data-detail-subtask]');
    if (!checkbox) return;
    const taskId = Number(checkbox.dataset.taskId || state.editingTask?.id || state.detailTask?.id);
    const subtaskId = Number(checkbox.dataset.subtaskToggle || checkbox.dataset.cardSubtask || checkbox.dataset.detailSubtask);
    if (taskId && subtaskId) toggleSubtask(taskId, subtaskId, checkbox.checked);
  });
  document.addEventListener('click', event => {
    const removeSubtask = event.target.closest('[data-subtask-delete]');
    if (removeSubtask) deleteSubtask(Number(removeSubtask.dataset.subtaskDelete));
    const removeAttachment = event.target.closest('[data-attachment-delete]');
    if (removeAttachment) deleteAttachment(Number(removeAttachment.dataset.attachmentDelete));
  });
  $('#taskDialog').addEventListener('close', () => { state.objectUrls.forEach(url => URL.revokeObjectURL(url)); state.objectUrls = []; });
  $('#detailDialog').addEventListener('close', () => { state.detailUrls.forEach(url => URL.revokeObjectURL(url)); state.detailUrls = []; });
  $('#editFromDetails').addEventListener('click', () => {
    const task = state.detailTask;
    $('#detailDialog').close();
    if (task) openTaskDialog(task);
  });
}

async function showAuthActionFromLink() {
  const params = new URLSearchParams(location.hash.slice(1));
  const inviteToken = params.get('invite');
  if (inviteToken) {
    history.replaceState(null, '', `${location.pathname}${location.search}`);
    showInvitationForm(inviteToken);
    return true;
  }
  const resetToken = params.get('reset');
  if (resetToken) {
    history.replaceState(null, '', `${location.pathname}${location.search}`);
    showResetConfirmForm(resetToken);
    return true;
  }
  return false;
}

async function init() {
  applyPreferences();
  bindEvents();
  localStorage.removeItem(LEGACY_TOKEN_KEY);
  sessionStorage.removeItem(LEGACY_TOKEN_KEY);
  try {
    await refreshCsrfToken();
    if (await showAuthActionFromLink()) return;
    state.user = await api('/auth/session');
    showApp();
  } catch {
    clearSession();
    showAuth();
  }
}

init();
