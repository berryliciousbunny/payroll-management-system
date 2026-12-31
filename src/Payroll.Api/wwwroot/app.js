'use strict';

const paths = {
  overview: '<rect x="3" y="3" width="8" height="8" rx="2"/><rect x="13" y="3" width="8" height="8" rx="2"/><rect x="3" y="13" width="8" height="8" rx="2"/><rect x="13" y="13" width="8" height="8" rx="2"/>',
  people: '<path d="M16 21v-2a4 4 0 0 0-4-4H8a4 4 0 0 0-4 4v2"/><circle cx="10" cy="7" r="4"/><path d="M20 21v-2a4 4 0 0 0-3-3.87M16 3.13a4 4 0 0 1 0 7.75"/>',
  calendar: '<rect x="3" y="5" width="18" height="16" rx="2"/><path d="M16 3v4M8 3v4M3 10h18M8 14h3M8 17h5"/>',
  wallet: '<rect x="3" y="5" width="18" height="15" rx="3"/><path d="M3 9h18M16 14h2"/>',
  invoice: '<path d="M6 3h12v18l-3-2-3 2-3-2-3 2V3Z"/><path d="M9 8h6M9 12h6M9 16h3"/>',
  building: '<path d="M4 21h16M6 21V5l9-2v18M15 9h3v12M9 8h3M9 12h3M9 16h3"/>',
  chart: '<path d="M4 20h17M6 16v-5M11 16V6M16 16V9M21 16V3"/>',
  clock: '<circle cx="12" cy="12" r="9"/><path d="M12 7v5l3 2"/>',
  plus: '<path d="M12 5v14M5 12h14"/>',
  chevron: '<path d="m9 18 6-6-6-6"/>',
  search: '<circle cx="10.5" cy="10.5" r="6.5"/><path d="m16 16 5 5"/>',
  close: '<path d="m6 6 12 12M18 6 6 18"/>',
  menu: '<path d="M3 6h18M3 12h18M3 18h18"/>',
  layers: '<path d="m12 3 9 5-9 5-9-5 9-5ZM3 12l9 5 9-5M3 16l9 5 9-5"/>',
  check: '<path d="m5 12 4 4L19 6"/>',
  file: '<path d="M6 3h8l5 5v13H6V3Z"/><path d="M14 3v6h5M9 13h7M9 17h5"/>',
  settings: '<circle cx="12" cy="12" r="3"/><path d="M12 2v3M12 19v3M2 12h3M19 12h3M5 5l2 2M17 17l2 2M19 5l-2 2M7 17l-2 2"/>',
  userplus: '<circle cx="9" cy="7" r="4"/><path d="M2 21v-2a5 5 0 0 1 5-5h4a5 5 0 0 1 5 5v2M19 7v6M16 10h6"/>',
  download: '<path d="M12 3v12m-5-5 5 5 5-5M4 17v4h16v-4"/>'
};
function icon(name) {
  return '<svg viewBox="0 0 24 24" fill="none" stroke="currentColor" stroke-width="1.7" stroke-linecap="round" stroke-linejoin="round" aria-hidden="true">' + (paths[name] || paths.file) + '</svg>';
}
const $ = id => document.getElementById(id);
const esc = value => String(value ?? '').replace(/[&<>"']/g, c => ({'&':'&amp;','<':'&lt;','>':'&gt;','"':'&quot;',"'":'&#39;'}[c]));
const today = () => { const d = new Date(); return [d.getFullYear(), String(d.getMonth()+1).padStart(2,'0'), String(d.getDate()).padStart(2,'0')].join('-'); };
const monthEnd = () => {
  const d = new Date(), last = new Date(d.getFullYear(),d.getMonth()+1,0).getDate();
  return today().slice(0,7) + '-' + String(last).padStart(2,'0');
};
const fmtDate = value => {
  if (!value) return '—';
  const d = new Date(String(value).slice(0,10) + 'T12:00:00');
  return Number.isNaN(d.getTime()) ? esc(value) : d.toLocaleDateString(undefined, {month:'short', day:'numeric', year:'numeric'});
};
const nav = [
  ['overview','Overview','overview'], ['employees','Employees','people'],
  ['leave','Leave','calendar'], ['payroll','Payroll','wallet'],
  ['invoicing','Invoicing','invoice'], ['reports','Reports','chart'], ['calendar','Calendar','calendar'],
  ['notifications','Notifications','clock'], ['portal','Employee workspace','people'],
  ['employer','Employer dashboard','building'], ['admin','Administration','settings'],
  ['accounts','Sign-in access','userplus'], ['settings','Workspace','settings']
];
// The server checks every request too. These lists only keep screens and buttons people cannot use out of sight.
const employeePages = ['portal','calendar'], adminPages = ['admin','accounts'];
const employeeActions = ['leave-request','cancel','password'];
const adminActions = ['leaveRate','leaveException','leaveExceptionRemove','leave-type','holiday','tax','usPolicy','vnPolicy','account','accountEdit','accountReset','accountRemove'];
const role = () => company()?.role || (state.user?.systemAdmin ? 'Admin' : '');
const roleName = () => state.user?.systemAdmin ? 'System administrator' : {Admin:'Administrator'}[role()] || role();
const canOpen = page => role() === 'Employee' ? employeePages.includes(page) : role() === 'Admin' || !adminPages.includes(page);
const can = action => action === 'company' ? !!state.user?.systemAdmin :
  role() === 'Employee' ? employeeActions.includes(action) : role() === 'Admin' || !adminActions.includes(action);
const collections = ['employees','employee-history','leave-types','holidays','unpaid-leave-exceptions','leave-balances','leave-requests','leave-ledger',
  'pay-components','compensations','employee-components','tax-rules','us-tax-policies','employee-tax-profiles','country-payroll-profiles','vietnam-tax-policies','tax-remittances','pay-runs','pay-lines','payslips',
  'clients','invoices','invoice-lines','payments'];
const state = { page:'overview', tab:{leave:'leave-requests', payroll:'pay-runs', invoicing:'invoices', accounts:'accounts'}, user:null,
  companies:[], companyId:'', data:{}, loading:true, error:'', search:'', generation:0,
  portalEmployee:'', calendarMonth:today().slice(0,7), report:null };
const company = () => state.companies.find(c => c.id === state.companyId);
const rows = key => state.data[key] || [];
const lookup = (key,id) => rows(key).find(x => x.id === id);
const employeeName = id => lookup('employees',id)?.fullName || 'Unknown employee';
const typeName = id => lookup('leave-types',id)?.name || 'Unknown type';
const clientName = id => lookup('clients',id)?.name || 'Unknown client';
const money = (value,currency) => {
  try { return new Intl.NumberFormat(undefined,{style:'currency',currency:currency || company()?.currency || 'USD'}).format(value || 0); }
  catch { return Number(value || 0).toFixed(2); }
};
const recordCurrency = x => x.currency || lookup('pay-runs',x.payRunId)?.currency || company()?.currency;
function badge(value) {
  const v = String(value || '');
  const tone = ['Approved','Paid','Finalised','Active','Sent'].includes(v) ? 'good' :
    ['Pending','Review','Draft','PartiallyPaid','Temporary password'].includes(v) ? 'wait' : ['Rejected','Cancelled','Void','Locked'].includes(v) ? 'bad' : '';
  return '<span class="badge ' + tone + '">' + esc(v.replace(/([a-z])([A-Z])/g,'$1 $2')) + '</span>';
}
function btn(label, action, ico='plus', extra='') {
  if (action !== 'portal-request' && !can(action)) return '';
  return '<button class="button primary" data-action="' + esc(action) + '" ' + extra + '>' + icon(ico) + esc(label) + '</button>';
}
function empty(title, detail, ico='file') {
  return '<div class="empty"><span class="empty-icon">' + icon(ico) + '</span><strong>' + esc(title) + '</strong><p>' + esc(detail) + '</p></div>';
}
function toast(message) {
  $('toast').textContent = message;
  $('toast').classList.add('show');
  clearTimeout(toast.timer);
  toast.timer = setTimeout(() => $('toast').classList.remove('show'), 3200);
}
async function request(path, method='GET', body) {
  const options = {method, headers:{'Accept':'application/json'}};
  if (body !== undefined) { options.headers['Content-Type'] = 'application/json'; options.body = JSON.stringify(body); }
  const response = await fetch(path, options);
  const content = await response.text();
  let result;
  try { result = content ? JSON.parse(content) : null; } catch { result = null; }
  if (response.status === 401 && state.user) signedOut('Your session has ended. Sign in again.');
  if (!response.ok) {
    const error = new Error(result?.error || result?.title || 'Request failed (' + response.status + ').');
    error.code = result?.code;
    error.details = result;
    throw error;
  }
  return result;
}
const base = () => '/api/companies/' + encodeURIComponent(state.companyId);
async function fetchCollection(key) {
  let all = [], page = 1;
  while (true) {
    const result = await request(base() + '/' + key + '?page=' + page + '&pageSize=100');
    all.push(...result.items);
    if (all.length >= result.totalCount || result.items.length === 0) return all;
    page++;
  }
}
async function fetchCompanyData() {
  if (role() === 'Employee') {
    const own = await request(base() + '/my-workspace');
    return {employees:own.employees,'leave-types':own.leaveTypes,holidays:own.holidays,'leave-balances':own.leaveBalances,
      'leave-requests':own.leaveRequests,payslips:own.payslips,'pay-runs':own.payRuns};
  }
  const keys = role() === 'Admin' ? [...collections,'accounts'] : collections;
  return Object.fromEntries(await Promise.all(keys.map(async key => [key, await fetchCollection(key)])));
}
async function loadCompanyData() {
  const generation = ++state.generation;
  state.loading = true; state.error = ''; state.data = {}; render();
  if (!state.companyId) { state.loading = false; render(); return; }
  try {
    const data = await fetchCompanyData();
    if (generation !== state.generation) return;
    state.data = data;
  } catch (e) {
    if (generation !== state.generation) return;
    state.error = e.message || 'Could not load workspace data.';
  }
  if (generation === state.generation) { state.loading = false; render(); }
  if (state.page === 'reports') loadReport();
}
async function loadCompanies(preferred) {
  try {
    state.companies = await request('/api/companies');
    const saved = preferred || localStorage.getItem('payroll-company');
    state.companyId = state.companies.some(c => c.id === saved) ? saved : (state.companies[0]?.id || '');
    if (state.companyId) localStorage.setItem('payroll-company',state.companyId);
    await loadCompanyData();
  } catch (e) { state.loading = false; state.error = e.message || 'Could not load companies.'; render(); }
}
const homePage = () => canOpen('overview') ? 'overview' : 'portal';
function navigate(page) {
  if (!nav.some(n => n[0] === page) || !canOpen(page)) page = homePage();
  state.page = page; state.search = '';
  if (location.hash !== '#' + page) location.hash = page;
  $('sidebar').classList.remove('open'); $('nav-scrim').classList.remove('open');
  render();
  if (page === 'reports' && state.companyId) loadReport();
}
function renderChrome() {
  if (!canOpen(state.page)) state.page = homePage();
  $('new-company').hidden = !can('company');
  $('account-name').textContent = state.user?.fullName || '';
  $('account-role').textContent = roleName();
  $('account-button').textContent = (state.user?.fullName || '').split(/\s+/).map(w => w[0]).join('').slice(0,2).toUpperCase();
  $('navigation').innerHTML = nav.filter(n => canOpen(n[0])).map(n => '<button class="nav-item ' + (state.page === n[0] ? 'active' : '') +
    '" data-nav="' + n[0] + '" ' + (state.page === n[0] ? 'aria-current="page"' : '') + '>' + icon(n[2]) + esc(n[1]) + '</button>').join('');
  $('crumb').textContent = nav.find(n => n[0] === state.page)[1];
  $('company-select').innerHTML = state.companies.length ? state.companies.map(c => '<option value="' + esc(c.id) +
    '" ' + (c.id === state.companyId ? 'selected' : '') + '>' + esc(c.name) + '</option>').join('') : '<option>No company</option>';
  $('company-select').disabled = !state.companies.length;
}
function heading(title, description, action='') {
  return '<div class="page-heading"><div><h1>' + esc(title) + '</h1><p>' + esc(description) + '</p></div>' + action + '</div>';
}
function heroArt() {
  return '<div class="hero-art" aria-hidden="true"><svg viewBox="0 0 340 220" fill="none" preserveAspectRatio="xMidYMid slice">' +
    Array.from({length:10},(_,i) => '<ellipse cx="236" cy="112" rx="' + (28+i*15) + '" ry="' + (16+i*10) +
      '" transform="rotate(-27 236 112)" stroke="#bce9d5" stroke-opacity="' + (.16+i*.015) + '" stroke-width="1.2"/>').join('') +
    '<circle cx="264" cy="56" r="4" fill="#bce9d5"/><circle cx="145" cy="154" r="3" fill="#bce9d5"/></svg></div>';
}
function metric(label,value,caption,ico,tone) {
  return '<div class="metric"><div class="metric-top"><span class="metric-icon tone-' + tone + '">' + icon(ico) +
    '</span>' + esc(label) + '</div><div class="metric-value">' + esc(value) + '</div><div class="metric-caption">' + esc(caption) + '</div></div>';
}
function dashboard() {
  const runs = rows('pay-runs').filter(x => x.status !== 'Cancelled').sort((a,b) => a.periodStart.localeCompare(b.periodStart));
  const latest = runs.at(-1);
  const pending = rows('leave-requests').filter(x => x.status === 'Pending');
  const invoices = rows('invoices');
  const outstanding = invoices.filter(x => ['Sent','PartiallyPaid'].includes(x.status)).reduce((s,x) => s+x.total-x.amountPaid,0);
  const hero = '<section class="hero">' + heroArt() + '<div class="hero-copy"><div class="eyebrow">PAYROLL WORKSPACE</div><h2>' +
    esc(company()?.name || 'Your workspace at a glance') + '</h2><p>' +
    (company() ? 'Manage your people, leave and payroll from one workspace.' : 'Create a company to start managing employees, leave and payroll.') + '</p></div></section>';
  const metrics = '<div class="metrics">' +
    metric('Employees',rows('employees').filter(e => e.active && (!e.endDate || e.endDate >= today())).length,'Active records','people',0) +
    metric('Pending leave',pending.length,'Awaiting a decision','calendar',1) +
    metric('Latest gross',latest ? money(latest.totalGross,recordCurrency(latest)) : '—',latest ? fmtDate(latest.periodStart) : 'No pay runs yet','wallet',2) +
    metric('Outstanding invoices',money(outstanding),'Sent and partially paid','invoice',3) + '</div>';
  const chartRuns = runs.filter(r => recordCurrency(r) === (latest && recordCurrency(latest))).slice(-8);
  const max = Math.max(1,...chartRuns.map(r => r.totalGross));
  const chart = chartRuns.length ? chartRuns.map(r => '<div class="bar-group" title="' + esc(fmtDate(r.periodStart) + ': ' + money(r.totalGross,recordCurrency(r)) + ' gross, ' + money(r.totalNet,recordCurrency(r)) + ' net') +
    '"><span class="bar" style="height:' + Math.max(2,r.totalGross/max*145) + 'px"></span><span class="bar net" style="height:' +
    Math.max(2,r.totalNet/max*145) + 'px"></span><span class="chart-label">' + esc(r.periodStart.slice(5,7) + '/' + r.periodStart.slice(2,4)) + '</span></div>').join('') :
    '<div class="chart-empty">Pay run totals will appear here.</div>';
  const actions = [['employee','userplus','Add employee','Create a new employee record'],['leave-request','calendar','Request leave','Record a leave request'],
    ['run','wallet','Calculate payroll','Prepare a pay run'],['invoice','invoice','Create invoice','Prepare a client invoice']];
  const quick = actions.map((a,i) => '<button class="quick-action" data-action="' + a[0] + '"><span class="action-icon tone-' + i + '">' + icon(a[1]) +
    '</span><span><strong>' + a[2] + '</strong><small>' + a[3] + '</small></span><span class="arrow">' + icon('chevron') + '</span></button>').join('');
  const activity = [...pending].sort((a,b) => b.createdAt.localeCompare(a.createdAt)).slice(0,5);
  return heading('Overview','A snapshot of your payroll workspace.',btn(company() ? 'Add employee' : 'Create company',company() ? 'employee' : 'company','plus')) +
    hero + metrics + '<div class="dashboard-grid"><section class="card"><div class="card-head"><div><h2>Payroll summary</h2><p>Gross and net by pay period</p></div>' +
    '<button class="text-button" data-nav="payroll">View payroll</button></div><div class="chart ' + (runs.length ? 'has-bars' : '') + '">' + chart +
    '</div><div class="legend"><span><i class="dot"></i>Gross</span><span><i class="dot dark"></i>Net</span></div></section>' +
    '<section class="card"><div class="card-head"><div><h2>Quick actions</h2><p>Common workspace tasks</p></div></div><div class="quick-list">' + quick + '</div></section></div>' +
    '<section class="card"><div class="card-head"><div><h2>Pending leave requests</h2><p>Requests waiting for review</p></div><button class="text-button" data-nav="leave">View leave</button></div>' +
    (activity.length ? renderTable('leave-requests',activity) : empty('No pending requests','New leave requests will appear here.','calendar')) + '</section>';
}

const column = (label, fn) => [label,fn];
const text = key => x => esc(x[key] ?? '—');
const date = key => x => fmtDate(x[key]);
const amount = key => x => esc(money(x[key],recordCurrency(x)));
const status = key => x => badge(x[key]);
const emp = key => x => esc(employeeName(x[key]));
const typ = key => x => esc(typeName(x[key]));
const client = key => x => esc(clientName(x[key]));
const columns = {
  employees: [column('Employee',x => '<strong>' + esc(x.fullName) + '</strong><div class="cell-muted">#' + esc(x.number) + '</div>'),
    column('Department',text('department')),column('Job title',text('jobTitle')),column('Started',date('startDate')),
    column('Status',x => badge(x.endDate && x.endDate < today() ? 'Ended' : 'Active'))],
  'leave-requests': [column('Employee',emp('employeeId')),column('Type',typ('leaveTypeId')),
    column('From',date('startDate')),column('To',date('endDate')),column('Days',text('days')),column('Status',status('status'))],
  'leave-types': [column('Leave type',text('name')),column('Paid',x => x.paid ? 'Yes' : 'No'),
    column('Monthly accrual',text('monthlyAccrual')),column('Maximum balance',text('maximumBalance'))],
  holidays: [column('Holiday',text('name')),column('Date',date('date'))],
  'leave-balances': [column('Employee',emp('employeeId')),column('Type',typ('leaveTypeId')),column('Balance (days)',text('balance'))],
  'leave-ledger': [column('Employee',emp('employeeId')),column('Type',typ('leaveTypeId')),column('Reference',text('reference')),
    column('Change',text('delta')),column('Reason',text('reason')),column('Date',date('createdAt'))],
  'pay-runs': [column('Period',x => '<strong>' + fmtDate(x.periodStart) + ' – ' + fmtDate(x.periodEnd) + '</strong>'),
    column('Country',text('payrollCountry')),column('Pay date',date('payDate')),column('Gross',amount('totalGross')),column('Net',amount('totalNet')),column('Status',status('status'))],
  payslips: [column('Employee',emp('employeeId')),column('Generated',date('generatedAt')),column('Gross',amount('gross')),
    column('Deductions',amount('deductions')),column('Net',amount('net'))],
  'pay-lines': [column('Employee',emp('employeeId')),column('Gross',amount('gross')),column('Tax',amount('tax')),
    column('Insurance',amount('insurance')),column('Deductions',amount('deductions')),column('Net',amount('net'))],
  'pay-components': [column('Component',text('name')),column('Kind',text('kind')),column('Amount',amount('amount')),
    column('Taxable',x => x.taxable ? 'Yes' : 'No')],
  compensations: [column('Employee',emp('employeeId')),column('Monthly base',amount('monthlyBase')),
    column('Effective from',date('effectiveFrom')),column('Effective to',date('effectiveTo'))],
  'employee-components': [column('Employee',emp('employeeId')),column('Component',x => esc(lookup('pay-components',x.payComponentId)?.name || 'Unknown component')),
    column('Effective from',date('effectiveFrom'))],
  'tax-rules': [column('Effective from',date('effectiveFrom')),column('Insurance rate',x => esc((x.insuranceRate*100).toFixed(2) + '%')),
    column('Brackets',x => { try { return esc(JSON.parse(x.bracketsJson).length); } catch { return '—'; } })],
  'us-tax-policies': [column('Year',text('year')),column('Employer pays employee taxes',x => x.employerPaysEmployeeTaxes ? 'Yes' : 'No')],
  'employee-tax-profiles': [column('Employee',emp('employeeId')),column('Year',text('year')),column('Filing status',text('filingStatus')),column('Jurisdiction',text('jurisdiction'))],
  'country-payroll-profiles': [column('Employee',emp('employeeId')),column('Year',text('year')),column('Country',text('country')),column('Currency',text('currency')),column('Review',x => x.singleJurisdictionConfirmed && !x.crossBorder ? 'Confirmed' : 'Needs review')],
  'vietnam-tax-policies': [column('Year',text('year')),column('Effective from',date('effectiveFrom')),column('Employer pays PIT',x => x.employerPaysIncomeTax ? 'Yes' : 'No')],
  accounts: [column('Person',x => '<strong>' + esc(x.fullName) + '</strong><div class="cell-muted">' + esc(x.email) + '</div>'),
    column('Role',x => esc(x.role === 'Admin' ? 'Administrator' : x.role)),column('Employee record',x => x.employeeId ? esc(employeeName(x.employeeId)) : '—'),
    column('Last sign-in',date('lastSignInAt')),column('Status',status('status'))],
  'tax-remittances': [column('Tax code',text('taxCode')),column('Amount',amount('amount')),column('Paid date',date('paidDate')),column('Reference',text('reference'))],
  invoices: [column('Invoice',x => '<strong>' + esc(x.number) + '</strong>'),column('Client',client('clientId')),
    column('Due date',date('dueDate')),column('Total',amount('total')),column('Status',status('status'))],
  clients: [column('Client',text('name')),column('Email',text('email'))],
  payments: [column('Invoice',x => esc(lookup('invoices',x.invoiceId)?.number || 'Unknown invoice')),
    column('Amount',amount('amount')),column('Paid at',date('paidAt'))],
  'invoice-lines': [column('Invoice',x => esc(lookup('invoices',x.invoiceId)?.number || 'Unknown invoice')),
    column('Description',text('description')),column('Quantity',text('quantity')),column('Unit price',amount('unitPrice'))]
};
const sections = {
  employees: {title:'Employees',description:'Manage employee records and employment details.', tabs:[['employees','Employees']], actions:{employees:['employee','Add employee']}},
  leave: {title:'Leave',description:'Review requests, balances and leave policies.',
    tabs:[['leave-requests','Requests'],['leave-balances','Balances'],['leave-types','Leave types'],['holidays','Holidays'],['leave-ledger','Ledger']],
    actions:{'leave-requests':['leave-request','Request leave'],'leave-balances':['credit','Add leave days'],'leave-types':['leave-type','Add leave type'],holidays:['holiday','Add holiday']}},
  payroll: {title:'Payroll',description:'Prepare pay runs and manage compensation.',
    tabs:[['pay-runs','Pay runs'],['payslips','Payslips'],['pay-components','Components'],['compensations','Compensation'],['employee-components','Assignments'],['tax-rules','Tax rules'],['us-tax-policies','US tax policy'],['employee-tax-profiles','US tax profiles'],['country-payroll-profiles','Country profiles'],['vietnam-tax-policies','Vietnam tax policy'],['tax-remittances','Tax payments']],
    actions:{'pay-runs':['run','Calculate pay run'],'pay-components':['component','Add component'],compensations:['compensation','Set compensation'],
      'employee-components':['assignment','Assign component'],'tax-rules':['tax','Add tax rule'],
      'us-tax-policies':['usPolicy','Set US tax policy'],'employee-tax-profiles':['taxProfile','Set tax profile'],
      'country-payroll-profiles':['countryProfile','Set country profile'],'vietnam-tax-policies':['vnPolicy','Set Vietnam tax policy']}},
  invoicing: {title:'Invoicing',description:'Manage clients, invoices and payments.',
    tabs:[['invoices','Invoices'],['clients','Clients'],['payments','Payments'],['invoice-lines','Invoice lines']],
    actions:{invoices:['invoice','Create invoice'],clients:['client','Add client']}},
  accounts: {title:'Sign-in access',description:'Choose who can sign in to this company and what they can do.',
    tabs:[['accounts','People']],actions:{accounts:['account','Add person']}}
};
function renderTable(key, items) {
  const cols = columns[key] || [];
  return '<div class="table-wrap"><table><thead><tr>' + cols.map(c => '<th>' + esc(c[0]) + '</th>').join('') +
    '<th><span class="cell-muted">Details</span></th></tr></thead><tbody>' + items.map(x => '<tr>' +
      cols.map(c => '<td>' + c[1](x) + '</td>').join('') + '<td><button class="text-button" data-detail="' + esc(x.id) +
      '" data-key="' + esc(key) + '">View</button></td></tr>').join('') + '</tbody></table></div>';
}
function currentKey() {
  return state.page === 'employees' ? 'employees' : state.tab[state.page];
}
function filteredRows(key) {
  const search = state.search.trim().toLowerCase();
  return rows(key).filter(x => !search || JSON.stringify(x).toLowerCase().includes(search) ||
    (x.employeeId && employeeName(x.employeeId).toLowerCase().includes(search)) ||
    (x.clientId && clientName(x.clientId).toLowerCase().includes(search)));
}
function tableContent(key) {
  const list = filteredRows(key);
  return list.length ? renderTable(key,list) : empty(state.search ? 'No matching records' : 'No records yet',
    state.search ? 'Try another search.' : 'Records will appear here when you add them.','file');
}
function sectionPage() {
  const section = sections[state.page], key = currentKey();
  const action = section.actions[key];
  const tabs = section.tabs.length > 1 ? '<div class="tabs">' + section.tabs.map(t => '<button class="tab ' +
    (key === t[0] ? 'active' : '') + '" data-tab="' + t[0] + '">' + esc(t[1]) + '</button>').join('') + '</div>' : '';
  const extra = key === 'leave-balances' ? '<button class="button secondary" data-action="adjust">Adjust days</button><button class="button secondary" data-action="carryover">Carryover</button><button class="button secondary" data-action="accrue">Record accrual</button>' : '';
  return heading(section.title,section.description,action ? '<div class="row-actions">' + extra + btn(action[1],action[0]) + '</div>' : '') + tabs +
    '<section class="card"><div class="toolbar"><label class="search">' + icon('search') +
    '<input id="table-search" placeholder="Search records" value="' + esc(state.search) + '" aria-label="Search records"></label>' +
    '<span class="cell-muted">' + rows(key).length + ' records</span></div><div id="table-content">' + tableContent(key) + '</div></section>';
}
const countryNames = {US:'United States',VN:'Vietnam'};
const companyLeaveRate = () => ({days:company().unpaidLeaveDayDivisor,allowances:company().unpaidLeaveIncludesAllowances});
const exceptionLeaveRate = x => ({days:x.dayDivisor,allowances:x.includesAllowances});
const exceptionTarget = x => x.department || countryNames[x.country] || x.country;
function leaveRateText(rate) {
  return (rate.allowances ? 'Base pay plus allowances' : 'Base pay only') + ' ÷ ' +
    (rate.days ? rate.days + ' days' : 'working days in the month');
}
// Departments and countries that do not have their own rate yet. Upper and lower case count as the same department.
function leaveRateTargets() {
  const taken = new Set(rows('unpaid-leave-exceptions').map(x => x.department ? 'department:' + x.department.toLowerCase() : 'country:' + x.country));
  const departments = new Map(rows('employees').map(x => [x.department.toLowerCase(),x.department]));
  return [...[...departments].sort((a,b) => a[0].localeCompare(b[0])).map(([key,name]) => ['department:' + key,['department:' + name,'Department · ' + name]]),
    ...Object.entries(countryNames).map(([code,name]) => ['country:' + code,['country:' + code,'Country · ' + name]])]
    .filter(([key]) => !taken.has(key)).map(([,option]) => option);
}
function leaveRateCard() {
  const exceptions = [...rows('unpaid-leave-exceptions')].sort((a,b) => !a.department - !b.department || exceptionTarget(a).localeCompare(exceptionTarget(b)));
  const action = (x,name,label) => can(name) ? '<button class="text-button" data-action="' + name + '" data-key="unpaid-leave-exceptions" data-id="' +
    esc(x.id) + '" aria-label="' + esc(label + ' rate for ' + exceptionTarget(x)) + '">' + label + '</button>' : '';
  return '<br><section class="card"><div class="card-head"><div><h2>Unpaid leave rate</h2><p>' + esc(company().name + ' · ' + leaveRateText(companyLeaveRate())) +
    '</p></div>' + btn('Change rate','leaveRate','settings') + '</div>' +
    '<div class="card-head"><div><h3>Departments and countries</h3><p>These replace the company rate. If both match a person, the department rate is used.</p></div>' +
    (can('leaveException') && leaveRateTargets().length ? '<button class="button secondary" data-action="leaveException">' + icon('plus') + 'Add rate</button>' : '') + '</div>' +
    (exceptions.length ? '<div class="table-wrap"><table><thead><tr><th>Applies to</th><th>Type</th><th>Rate</th><th></th></tr></thead><tbody>' +
      exceptions.map(x => '<tr><td><strong>' + esc(exceptionTarget(x)) + '</strong></td><td>' + (x.department ? 'Department' : 'Country') + '</td><td>' +
        esc(leaveRateText(exceptionLeaveRate(x))) + '</td><td>' + action(x,'leaveException','Edit') + action(x,'leaveExceptionRemove','Remove') + '</td></tr>').join('') +
      '</tbody></table></div>' : empty('Everyone uses the company rate','Departments and countries with their own rate will appear here.','people')) + '</section>';
}
function workspacePage() {
  return heading('Workspace','Manage company workspaces.',btn('Create company','company')) +
    '<section class="card"><div class="card-head"><div><h2>Companies</h2><p>Select a company to view its records.</p></div></div>' +
    (state.companies.length ? '<div class="table-wrap"><table><thead><tr><th>Company</th><th>Country</th><th>Currency</th><th></th></tr></thead><tbody>' +
      state.companies.map(c => '<tr><td><strong>' + esc(c.name) + '</strong><div class="cell-muted">' + esc(c.slug) + '</div></td><td>' +
        esc(c.country) + '</td><td>' + esc(c.currency) + '</td><td>' + (c.id === state.companyId ? badge('Active') :
        '<button class="text-button" data-company="' + esc(c.id) + '">Select</button>') + '</td></tr>').join('') + '</tbody></table></div>' :
      empty('No companies','Create your first company to get started.','building')) + '</section>' +
    (company() ? leaveRateCard() : '');
}
async function loadReport() {
  const id = state.companyId;
  state.report = null;
  try {
    const report = await request(base() + '/reports');
    if (id !== state.companyId) return;
    state.report = report;
  } catch (e) { toast(e.message); }
  if (state.page === 'reports') render();
}
function reportPage() {
  const report = state.report;
  const exports = ['employees','payroll','invoices'].map(kind => '<div class="row-actions"><strong>' + esc(kind) +
    '</strong>' + ['csv','xlsx'].map(format => '<a class="button secondary" href="' + base() + '/exports/' + kind +
      '?format=' + format + '" download>' + format.toUpperCase() + '</a>').join('') + '</div>').join('');
  const group = (title, items, renderRow) => '<section class="card"><div class="card-head"><h2>' + title + '</h2></div>' +
    (items?.length ? '<div class="details" style="padding:0 20px 16px">' + items.map(renderRow).join('') + '</div>' :
      empty('No data yet','Finalise payroll or approve leave to populate this report.')) + '</section>';
  const row = (a,b) => '<div class="detail-row"><span>' + esc(a) + '</span><strong>' + esc(b) + '</strong></div>';
  return heading('Reports','Review payroll costs and leave trends.') +
    '<div class="dashboard-grid">' +
    group('Monthly payroll',report?.monthly,x => row(x.year + '-' + String(x.month).padStart(2,'0') + ' · ' + (x.currency || ''),money(x.gross,x.currency) + ' gross · ' + money(x.net,x.currency) + ' net')) +
    group('Department spending',report?.departments,x => row(x.department + ' · ' + (x.currency || ''),money(x.gross,x.currency))) + '</div>' +
    '<div class="dashboard-grid">' + group('Approved leave',report?.leave,x => row(x.year + '-' + String(x.month).padStart(2,'0'),x.days + ' days')) +
    '<section class="card"><div class="card-head"><h2>Export records</h2></div><div class="details" style="padding:0 20px 20px">' + exports + '</div></section></div>';
}
function calendarPage() {
  const first = new Date(state.calendarMonth + '-01T12:00:00');
  const year = first.getFullYear(), month = first.getMonth();
  const count = new Date(year,month+1,0).getDate(), offset = (first.getDay()+6)%7;
  const events = {};
  const add = (day,label,key,id) => { (events[day] ||= []).push({label,key,id}); };
  for (const x of rows('leave-requests').filter(x => x.status === 'Approved' || x.status === 'Pending')) {
    for (let d=1;d<=count;d++) {
      const date = state.calendarMonth + '-' + String(d).padStart(2,'0');
      if (date >= x.startDate && date <= x.endDate) add(d,employeeName(x.employeeId) + ' · ' + typeName(x.leaveTypeId),'leave-requests',x.id);
    }
  }
  for (const x of rows('pay-runs')) if (x.status !== 'Cancelled' && x.payDate?.startsWith(state.calendarMonth)) add(Number(x.payDate.slice(-2)),'Pay date','pay-runs',x.id);
  for (const x of rows('holidays')) if (x.date?.startsWith(state.calendarMonth)) add(Number(x.date.slice(-2)),x.name,'holidays',x.id);
  const cells = Array.from({length:offset},() => '<div class="calendar-cell muted"></div>').join('') +
    Array.from({length:count},(_,i) => '<div class="calendar-cell"><strong>' + (i+1) + '</strong>' +
      (events[i+1] || []).map(e => '<button class="calendar-event" data-detail="' + esc(e.id) + '" data-key="' + e.key + '">' + esc(e.label) + '</button>').join('') + '</div>').join('');
  return heading('Calendar','Leave, holidays and payroll dates.') + '<section class="card"><div class="card-head"><h2>' +
    esc(first.toLocaleDateString(undefined,{month:'long',year:'numeric'})) + '</h2><div class="row-actions">' +
    '<button class="button secondary" data-month="-1">Previous</button><button class="button secondary" data-month="1">Next</button></div></div>' +
    '<div class="calendar-grid">' + ['Mon','Tue','Wed','Thu','Fri','Sat','Sun'].map(d => '<div class="calendar-day">' + d + '</div>').join('') + cells + '</div></section>';
}
function notificationPage() {
  const alerts = rows('leave-requests').filter(x => x.status === 'Pending').map(x => ({
    title:employeeName(x.employeeId) + ' requested ' + typeName(x.leaveTypeId), date:x.createdAt,key:'leave-requests',id:x.id
  })).concat(rows('pay-runs').filter(x => x.status === 'Finalised').map(x => ({
    title:'Payroll finalised for ' + fmtDate(x.periodStart),date:x.finalisedAt || x.payDate,key:'pay-runs',id:x.id
  }))).sort((a,b) => String(b.date).localeCompare(String(a.date)));
  return heading('Notifications','Pending leave and completed payroll updates.') + '<section class="card">' +
    (alerts.length ? '<div class="quick-list">' + alerts.map(a => '<button class="quick-action" data-detail="' + esc(a.id) + '" data-key="' + a.key +
      '"><span class="action-icon">' + icon('clock') + '</span><span><strong>' + esc(a.title) + '</strong><small>' + fmtDate(a.date) + '</small></span></button>').join('') +
      '</div>' : empty('No updates','Leave and payroll updates will appear here.','clock')) + '</section>';
}
function portalPage() {
  const id = (lookup('employees',state.portalEmployee) && state.portalEmployee) || lookup('employees',company().employeeId)?.id || rows('employees')[0]?.id || '';
  state.portalEmployee = id;
  const slips = rows('payslips').filter(x => x.employeeId === id);
  const requests = rows('leave-requests').filter(x => x.employeeId === id);
  const balances = rows('leave-balances').filter(x => x.employeeId === id);
  const employee = lookup('employees',id);
  return heading('Employee workspace','Personal payroll and leave overview.') +
    (role() === 'Employee' ? '' : '<div class="role-notice">Employees see this page with only their own records.</div>') +
    '<section class="role-banner employee-banner"><div><div class="role-eyebrow">EMPLOYEE WORKSPACE</div><h2>' +
    esc(employee?.fullName || 'Employee overview') + '</h2><p>' + esc(employee?.jobTitle || 'Select an employee below') +
    (employee?.department ? ' · ' + esc(employee.department) : '') + '</p></div>' + icon('people') + '</section>' +
    '<div class="metrics role-metrics">' +
    metric('Leave balances',balances.length,'Recorded leave types','calendar',0) +
    metric('Pending requests',requests.filter(x => x.status === 'Pending').length,'Awaiting review','clock',1) +
    metric('Payslips',slips.length,'Available records','file',2) + '</div>' +
    '<div class="toolbar card">' + (role() === 'Employee' ? '<span class="subtle">Need time off?</span>' : '<label class="field">Employee<select id="portal-employee">' + peopleOptions().map(o =>
      '<option value="' + esc(o[0]) + '" ' + (o[0] === id ? 'selected' : '') + '>' + esc(o[1]) + '</option>').join('') + '</select></label>') +
      (id ? btn('Request leave','portal-request') : '') + '</div><br>' +
    [['Leave balances','leave-balances',balances],['Leave requests','leave-requests',requests],['Payslips','payslips',slips]].map(([title,key,items]) =>
      '<section class="card" style="margin-bottom:16px"><div class="card-head"><h2>' + title + '</h2></div>' +
      (items.length ? renderTable(key,items) : empty('No records','There are no records for this employee.')) + '</section>').join('');
}
function roleCard(title,description,ico,button) {
  return '<section class="card role-card"><span class="action-icon">' + icon(ico) +
    '</span><h2>' + esc(title) + '</h2><p>' + esc(description) + '</p>' + button + '</section>';
}
function employerPage() {
  const runs = rows('pay-runs').filter(x => ['Review','Approved'].includes(x.status));
  const leave = rows('leave-requests').filter(x => x.status === 'Pending');
  const finalised = rows('pay-runs').filter(x => x.status === 'Finalised');
  const recordList = (items,key) => items.length ? '<div class="role-records">' + items.slice(0,6).map(x =>
    '<button class="role-record" data-detail="' + esc(x.id) + '" data-key="' + key + '">' +
    '<span><strong>' + esc(key === 'pay-runs' ? (x.payrollCountry || 'Payroll') + ' · ' + fmtDate(x.periodStart) :
      employeeName(x.employeeId)) + '</strong><small>' + esc(key === 'pay-runs' ? x.status : typeName(x.leaveTypeId)) +
    '</small></span>' + icon('chevron') + '</button>').join('') + '</div>' :
    empty('Nothing waiting','Items will appear here when they need a decision.','check');
  return heading('Employer dashboard','Review payroll and staffing activity.') +
    '<section class="role-banner employer-banner"><div><div class="role-eyebrow">MANAGEMENT</div><h2>Payroll overview</h2>' +
    '<p>Review upcoming decisions and completed runs.</p></div>' + icon('building') + '</section>' +
    '<div class="metrics role-metrics">' +
    metric('Payroll decisions',runs.length,'Review or approved runs','wallet',0) +
    metric('Leave requests',leave.length,'Awaiting a decision','calendar',1) +
    metric('Finalised runs',finalised.length,'Completed payrolls','check',2) + '</div>' +
    '<div class="role-columns"><section class="card"><div class="card-head"><h2>Payroll review</h2></div>' +
    recordList(runs,'pay-runs') + '</section><section class="card"><div class="card-head"><h2>Leave decisions</h2></div>' +
    recordList(leave,'leave-requests') + '</section></div>' +
    '<div class="role-links"><button class="button secondary" data-nav="reports">' + icon('chart') + 'View reports</button>' +
    '<button class="button secondary" data-go-tab="pay-runs">' + icon('wallet') + 'Open payroll</button></div>';
}
function adminPage() {
  const go = (tab,label) => '<button class="button secondary" data-go-tab="' + esc(tab) + '">' + esc(label) + icon('chevron') + '</button>';
  return heading('Administration','Manage workspace records and payroll configuration.') +
    '<section class="role-banner admin-banner"><div><div class="role-eyebrow">ADMINISTRATION</div><h2>' +
    esc(company()?.name || 'Workspace') + '</h2><p>Company settings and payroll setup.</p></div>' + icon('settings') + '</section>' +
    '<div class="role-card-grid">' +
    roleCard('Company workspace','View company details and create a workspace.','building',
      '<button class="button secondary" data-nav="settings">Workspace settings</button>') +
    roleCard('Sign-in access',rows('accounts').length + ' people can sign in to this company.','userplus',
      '<button class="button secondary" data-nav="accounts">Manage access</button>') +
    roleCard('Employee records',rows('employees').length + ' employee records.','people',
      '<button class="button secondary" data-nav="employees">Manage employees</button>') +
    roleCard('Country payroll',rows('country-payroll-profiles').length + ' country profiles.','wallet',
      go('country-payroll-profiles','Country profiles')) +
    roleCard('US tax policies','Review federal and local payroll settings.','file',go('us-tax-policies','US tax policy')) +
    roleCard('Vietnam tax policies','Review income tax and contribution settings.','file',go('vietnam-tax-policies','Vietnam tax policy')) +
    roleCard('Leave policies','Manage leave types and balances.','calendar',
      '<button class="button secondary" data-nav="leave">Open leave workspace</button>') + '</div>';
}
function extraPage() {
  if (state.page === 'reports') return reportPage();
  if (state.page === 'calendar') return calendarPage();
  if (state.page === 'notifications') return notificationPage();
  return portalPage();
}
function render() {
  renderChrome();
  const main = $('main');
  if (state.loading) { main.innerHTML = heading('Loading workspace','Fetching your workspace records.') + '<div class="card">' + empty('Loading…','Please wait.','clock') + '</div>'; return; }
  if (state.error) {
    main.innerHTML = heading('Workspace unavailable','The API could not be reached or returned an error.') +
      '<div class="notice">' + esc(state.error) + ' <button class="text-button" data-action="reload">Retry</button></div>';
    return;
  }
  if (!company() && !can('company')) main.innerHTML = heading('No company access','Your account is not linked to a company.') +
    '<section class="card">' + empty('Nothing to show yet','Ask your administrator to give you access to a company.','building') + '</section>';
  else if (state.page === 'overview') main.innerHTML = dashboard();
  else if (state.page === 'settings') main.innerHTML = workspacePage();
  else if (!company()) main.innerHTML = heading(nav.find(n => n[0] === state.page)[1],'Create a company to get started.') +
    '<section class="card">' + empty('No company selected','Create a company to use this workspace.','building') +
    '<div style="text-align:center;padding:0 0 24px">' + btn('Create company','company') + '</div></section>';
  else if (state.page === 'employer') main.innerHTML = employerPage();
  else if (state.page === 'admin') main.innerHTML = adminPage();
  else if (['reports','calendar','notifications','portal'].includes(state.page)) main.innerHTML = extraPage();
  else main.innerHTML = sectionPage();
}
function selectCompany(id) {
  if (!state.companies.some(c => c.id === id)) return;
  state.companyId = id; localStorage.setItem('payroll-company',id); state.search = '';
  loadCompanyData();
}

const field = (name,label,type='text',options=null,value='',optional=false) => ({name,label,type,options,value,optional});
const choices = (key, labelFn) => rows(key).map(x => [x.id,labelFn(x)]);
const peopleOptions = () => choices('employees', x => '#' + x.number + ' · ' + x.fullName);
const typeOptions = () => choices('leave-types', x => x.name);
const clientOptions = () => choices('clients', x => x.name);
const idOptions = (key,fn) => choices(key,fn);
const roleOptions = [['Employee','Employee · sees only their own leave and payslips'],['Employer','Employer · runs payroll, leave and invoicing'],
  ['Admin','Administrator · also manages access, tax rules and leave policies']];
const leaveRateFields = rate => [
  field('dayCount','Divide monthly pay by','select',[['month','Working days in the month'],['26','26 days'],['22','22 days'],['custom','Another number of days']],
    !rate.days ? 'month' : [22,26].includes(rate.days) ? String(rate.days) : 'custom'),
  field('customDays','Number of days (only for another number)','text',null,rate.days && ![22,26].includes(rate.days) ? rate.days : '',true),
  field('payBasis','Pay to use','select',[['base','Base pay only'],['monthly','Base pay plus allowances']],rate.allowances ? 'monthly' : 'base')];
function leaveRateBody(v) {
  const custom = Number(v.customDays);
  if (v.dayCount === 'custom' && !(custom >= 1 && custom <= 31)) throw new Error('Enter a number of days from 1 to 31.');
  return {dayDivisor:v.dayCount === 'month' ? null : v.dayCount === 'custom' ? custom : Number(v.dayCount),includeAllowances:v.payBasis === 'monthly'};
}
const accountPath = x => '/accounts/' + x.id;
const forms = {
  password: () => ({title:'Change password',path:'/api/auth/password',standalone:true,fields:[
    field('currentPassword','Current password','password'),field('newPassword','New password (at least 12 characters)','password')]}),
  account: () => ({title:'Add person',path:'/accounts',page:'accounts',done:showTemporaryPassword,fields:[
    field('fullName','Full name'),field('email','Email','email'),field('role','Role','select',roleOptions),
    field('employeeId','Employee record (needed for the Employee role)','select',peopleOptions(),'',true)]}),
  accountEdit: x => ({title:'Change access',path:accountPath(x),method:'PUT',page:'accounts',fields:[
    field('role','Role','select',roleOptions,x.role),
    field('employeeId','Employee record (needed for the Employee role)','select',peopleOptions(),x.employeeId || '',true)]}),
  accountReset: x => ({title:'Reset password',path:accountPath(x) + '/reset-password',page:'accounts',done:showTemporaryPassword,
    confirm:'Sign ' + x.fullName + ' out everywhere and create a temporary password?',fields:[]}),
  accountRemove: x => ({title:'Remove access',path:accountPath(x),method:'DELETE',page:'accounts',
    confirm:'Stop ' + x.fullName + ' from opening this company? Their employee and payroll records stay.',fields:[]}),
  company: () => ({title:'Create company',path:'/api/companies',global:true,page:'settings',fields:[
    field('name','Company name'),field('slug','Company slug'),field('country','Country'),field('currency','Currency code','text',null,'USD')]}),
  leaveRate: () => ({title:'Set unpaid leave rate',path:'/unpaid-leave-rate',method:'PUT',page:'settings',reloadCompanies:true,
    fields:leaveRateFields(companyLeaveRate()),body:leaveRateBody}),
  leaveException: x => ({title:x ? 'Unpaid leave rate for ' + exceptionTarget(x) : 'Add department or country rate',
    path:'/unpaid-leave-exceptions',method:'PUT',page:'settings',
    fields:[...(x ? [] : [field('target','Applies to','select',leaveRateTargets())]),...leaveRateFields(x ? exceptionLeaveRate(x) : companyLeaveRate())],
    body:v => {
      const [kind,name] = x ? [x.department ? 'department' : 'country',x.department || x.country] : [v.target.slice(0,v.target.indexOf(':')),v.target.slice(v.target.indexOf(':') + 1)];
      return {[kind]:name,...leaveRateBody(v)};
    }}),
  leaveExceptionRemove: x => ({title:'Remove rate',path:'/unpaid-leave-exceptions/' + x.id,method:'DELETE',page:'settings',
    confirm:'Remove the unpaid leave rate for ' + exceptionTarget(x) + '? The next matching rate is used instead. Existing pay runs keep their amounts.',fields:[]}),
  employee: x => ({title:x ? 'Edit employee' : 'Add employee',path:'/employees' + (x ? '/' + x.id : ''),method:x ? 'PUT' : 'POST',
    page:'employees',fields:[field('number','Employee number','number',null,x?.number || ''),
      field('fullName','Full name','text',null,x?.fullName || ''),field('workEmail','Work email','email',null,x?.workEmail || ''),
      field('jobTitle','Job title','text',null,x?.jobTitle || ''),field('department','Department','text',null,x?.department || ''),
      field('startDate','Start date','date',null,x?.startDate || today()),
      field('managerId','Manager','select',peopleOptions().filter(o => o[0] !== x?.id),x?.managerId || '',true)]}),
  end: x => ({title:'Set employment end date',path:'/employees/' + x.id + '/end',page:'employees',query:true,
    fields:[field('endDate','End date','date',null,x.endDate || today())]}),
  'leave-type': () => ({title:'Add leave type',path:'/leave-types',page:'leave',tab:'leave-types',fields:[
    field('name','Type name'),field('paid','Paid leave','checkbox',null,true),
    field('monthlyAccrual','Monthly accrual (days)','number',null,0),field('maximumBalance','Maximum balance','number',null,20)]}),
  holiday: () => ({title:'Add holiday',path:'/holidays',page:'leave',tab:'holidays',
    fields:[field('name','Holiday name'),field('date','Date','date',null,today())]}),
  'leave-request': x => ({title:'Request leave',path:'/leave-requests',page:'leave',tab:'leave-requests',fields:[
    field('employeeId','Employee','select',peopleOptions(),x?.employeeId || ''),field('leaveTypeId','Leave type','select',typeOptions(),x?.leaveTypeId || ''),
    field('startDate','Start date','date',null,x?.startDate || today()),field('endDate','End date','date',null,x?.endDate || today()),
    field('halfDay','Half day','checkbox',null,x?.halfDay || false),field('reason','Reason','textarea',null,x?.reason || '',true)]}),
  approve: x => ({title:'Approve leave request',path:'/leave-requests/' + x.id + '/decision',page:'leave',
    tab:'leave-requests',fixed:{approve:true},fields:[field('comment','Comment','textarea',null,'',true)]}),
  reject: x => ({title:'Reject leave request',path:'/leave-requests/' + x.id + '/decision',page:'leave',
    tab:'leave-requests',fixed:{approve:false},fields:[field('comment','Comment','textarea',null,'',true)]}),
  cancel: x => ({title:'Cancel leave request',path:'/leave-requests/' + x.id + '/cancel',page:'leave',
    tab:'leave-requests',confirm:'Cancel this pending leave request?',fields:[]}),
  accrue: () => ({title:'Record leave accrual',path:v => '/leave-balances/' + v.employeeId + '/' + v.leaveTypeId + '/accrue?month=' + v.month,
    page:'leave',tab:'leave-balances',noBody:true,fields:[field('employeeId','Employee','select',peopleOptions()),
      field('leaveTypeId','Leave type','select',typeOptions()),field('month','Month','date',null,today().slice(0,7) + '-01')]}),
  credit: x => ({title:'Add leave days',path:'/leave-balances/credits',page:'leave',tab:'leave-balances',fields:[
    field('employeeId','Employee','select',peopleOptions(),x?.employeeId || ''),
    field('leaveTypeId','Leave type','select',typeOptions(),x?.leaveTypeId || ''),
    field('days','Days to add','number',null,1),field('reason','Reason for adjustment','textarea')]}),
  adjust: () => ({title:'Adjust leave balance',path:'/leave-balances/adjustments',page:'leave',tab:'leave-balances',fields:[
    field('employeeId','Employee','select',peopleOptions()),field('leaveTypeId','Leave type','select',typeOptions()),
    field('days','Days to add or subtract','number',null,1),field('reason','Reason','textarea')]}),
  carryover: () => ({title:'Record year end carryover',path:'/leave-balances/carryover',page:'leave',tab:'leave-balances',fields:[
    field('employeeId','Employee','select',peopleOptions()),field('leaveTypeId','Leave type','select',typeOptions()),
    field('year','Year','number',null,Number(today().slice(0,4))),field('cap','Days to retain at most','number',null,10)]}),
  approveRun: x => ({title:'Approve pay run',path:'/pay-runs/' + x.id + '/approve',page:'payroll',tab:'pay-runs',
    confirm:'Approve the reviewed payroll totals?',fields:[]}),
  correction: x => ({title:'Create payroll correction',path:'/pay-runs/' + x.id + '/corrections',page:'payroll',tab:'pay-runs',
    fields:[field('reason','Correction reason','textarea'),field('lines','Employee adjustments','correction-lines')]}),
  countryCorrection: x => ({title:'Correct country payroll',path:'/pay-runs/' + x.id + '/country-corrections',
    page:'payroll',tab:'pay-runs',country:x.payrollCountry,employeeOptions:rows('pay-lines').filter(l => l.payRunId === x.id)
      .map(l => [l.employeeId,employeeName(l.employeeId)]),
    fields:[field('reason','Correction reason','textarea'),
      field('payDate','Correction pay date','date',null,new Date(new Date(x.payDate + 'T12:00:00Z').getTime() + 86400000).toISOString().slice(0,10)),
      field('lines','Wage and deduction changes','country-correction-lines')]}),
  component: () => ({title:'Add pay component',path:'/pay-components',page:'payroll',tab:'pay-components',fields:[
    field('name','Component name'),field('kind','Kind','select',[['Earning','Earning'],['Deduction','Deduction']],'Earning'),
    field('amount','Fixed amount','number',null,0),field('taxable','Taxable earning','checkbox',null,true),
    field('currency','Currency for country payroll','text',null,'',true)]}),
  compensation: () => ({title:'Set compensation',path:'/compensations',page:'payroll',tab:'compensations',fields:[
    field('employeeId','Employee','select',peopleOptions()),field('monthlyBase','Monthly base','number'),
    field('effectiveFrom','Effective from','date',null,today()),field('currency','Currency for country payroll','text',null,'',true)]}),
  assignment: () => ({title:'Assign pay component',path:'/employee-components',page:'payroll',tab:'employee-components',fields:[
    field('employeeId','Employee','select',peopleOptions()),
    field('payComponentId','Component','select',idOptions('pay-components',x => x.name)),
    field('effectiveFrom','Effective from','date',null,today())]}),
  tax: () => ({title:'Add tax rule',path:'/tax-rules',page:'payroll',tab:'tax-rules',fields:[
    field('effectiveFrom','Effective from','date',null,today()),field('insuranceRate','Insurance rate (0–1)','number',null,0),
    field('brackets','Progressive tax brackets','brackets')]}),
  usPolicy: x => ({title:'Set US tax policy',path:'/us-tax-policies',page:'payroll',tab:'us-tax-policies',fields:[
    field('year','Tax year','number',null,x?.year || 2027),
    field('employerPaysEmployeeTaxes','Company pays employee taxes through gross-up','checkbox',null,x?.employerPaysEmployeeTaxes ?? true),
    field('futaCreditRate','Verified FUTA credit rate (0–0.054)','number',null,x?.futaCreditRate ?? 0),
    field('additionalRules','Additional tax rules (JSON array)','json',null,x?.additionalRulesJson || '[]')]}),
  vnPolicy: x => ({title:'Set Vietnam tax policy',path:'/vietnam-tax-policies',page:'payroll',tab:'vietnam-tax-policies',fields:[
    field('year','Tax year','number',null,x?.year || 2027),
    field('effectiveFrom','Effective month start','date',null,x?.effectiveFrom || '2027-01-01'),
    field('employerPaysIncomeTax','Company pays employee PIT through gross-up','checkbox',null,x?.employerPaysIncomeTax ?? true),
    field('contributions','Verified contribution rules (JSON array)','json',null,x?.contributionsJson || '[]')]}),
  countryProfile: x => ({title:'Set country payroll profile',path:'/country-payroll-profiles',page:'payroll',tab:'country-payroll-profiles',fields:[
    field('employeeId','Employee','select',peopleOptions(),x?.employeeId || ''),
    field('year','Tax year','number',null,x?.year || 2027),
    field('country','Payroll country','select',[['US','United States'],['VN','Vietnam']],x?.country || ''),
    field('workCountry','Country where work is performed','text',null,x?.workCountry || ''),
    field('taxCountry','Accountant-confirmed tax country','text',null,x?.taxCountry || ''),
    field('currency','Payroll currency','select',[['USD','USD'],['VND','VND']],x?.currency || ''),
    field('crossBorder','Cross-border or multiple tax jurisdictions','checkbox',null,x?.crossBorder || false),
    field('singleJurisdictionConfirmed','Accountant confirmed single-country coverage','checkbox',null,x?.singleJurisdictionConfirmed || false),
    field('reviewReference','Accountant review reference','text',null,x?.reviewReference || '',true),
    field('vietnamResident','Vietnam tax resident','checkbox',null,x?.vietnamResident || false),
    field('vietnamProgressiveEligible','Confirmed eligible for resident progressive withholding','checkbox',null,x?.vietnamProgressiveEligible || false),
    field('vietnamDependents','Eligible Vietnam dependents','number',null,x?.vietnamDependents || 0),
    field('vietnamInsuranceSalary','Vietnam monthly insurable salary in VND','number',null,x?.vietnamInsuranceSalary || 0),
    field('vietnamCoveredCodes','Vietnam covered codes (JSON array)','json',null,x?.vietnamCoveredCodesJson || '[]')]}),
  taxProfile: x => ({title:'Set employee tax profile',path:'/employee-tax-profiles',page:'payroll',tab:'employee-tax-profiles',fields:[
    field('employeeId','Employee','select',peopleOptions(),x?.employeeId || ''),
    field('year','Tax year','number',null,x?.year || 2027),
    field('filingStatus','W-4 filing status','select',[['Single','Single / married separately'],['MarriedJointly','Married jointly'],['HeadOfHousehold','Head of household']],x?.filingStatus || 'Single'),
    ...[['multipleJobs','W-4 Step 2 checked'],['federalExempt','Federal withholding exempt'],['socialSecurityExempt','Social Security exempt'],['medicareExempt','Medicare exempt'],['futaExempt','FUTA exempt']].map(([k,l]) => field(k,l,'checkbox',null,x?.[k] || false)),
    ...[['annualOtherIncome','W-4 other income'],['annualDeductions','W-4 deductions'],['annualCredits','W-4 credits'],['extraWithholding','Extra withholding per pay'],['openingSocialSecurityWages','Opening Social Security wages'],['openingMedicareWages','Opening Medicare wages'],['openingFutaWages','Opening FUTA wages'],['openingOtherWages','Opening state/local wages']].map(([k,l]) => field(k,l,'number',null,x?.[k] || 0)),
    field('jurisdiction','State/local jurisdiction code (blank if none)','text',null,x?.jurisdiction || '',true),
    field('additionalOverrides','Additional per-pay tax overrides (JSON object)','json',null,x?.additionalOverridesJson || '{}')]}),
  taxPayment: x => ({title:'Record tax payment',path:'/pay-runs/' + x.id + '/tax-remittances',page:'payroll',tab:'tax-remittances',fields:[
    field('taxCode','Tax code'),field('amount','Amount paid','number'),field('paidDate','Paid date','date',null,today()),field('reference','Agency payment reference')]}),
  cancelRun: x => ({title:'Cancel pay run',path:'/pay-runs/' + x.id + '/cancel',page:'payroll',tab:'pay-runs',
    fields:[field('reason','Cancellation reason')]}),
  run: () => ({title:'Calculate pay run',path:'/pay-runs',page:'payroll',tab:'pay-runs',fields:[
    field('payrollCountry','Payroll country','select',[['US','United States'],['VN','Vietnam']],'',true),
    field('periodStart','Period start','date',null,today().slice(0,7) + '-01'),
    field('periodEnd','Period end','date',null,monthEnd()),
    field('payDate','Pay date','date',null,monthEnd())]}),
  finalise: x => ({title:'Finalise pay run',path:'/pay-runs/' + x.id + '/finalise',page:'payroll',tab:'pay-runs',
    confirm:'Finalise this pay run and generate payslip records?',fields:[]}),
  client: () => ({title:'Add client',path:'/clients',page:'invoicing',tab:'clients',fields:[
    field('name','Client name'),field('email','Email','email')]}),
  invoice: () => ({title:'Create invoice',path:'/invoices',page:'invoicing',tab:'invoices',fields:[
    field('clientId','Client','select',clientOptions()),field('number','Invoice number'),
    field('issueDate','Issue date','date',null,today()),field('dueDate','Due date','date',null,today()),field('lines','Invoice lines','lines')]}),
  send: x => ({title:'Mark invoice as sent',path:'/invoices/' + x.id + '/send',page:'invoicing',tab:'invoices',
    confirm:'Mark this invoice as sent? This updates its status without sending a message.',fields:[]}),
  payment: x => ({title:'Record payment',path:'/invoices/' + x.id + '/payments',page:'invoicing',tab:'invoices',
    fields:[field('amount','Payment amount','number',null,Math.max(0,x.total-x.amountPaid))]})
};
function fieldHtml(f) {
  const name = esc(f.name), required = f.optional ? '' : ' required';
  if (f.type === 'checkbox') return '<label class="check-field"><input type="checkbox" name="' + name + '" ' +
    (f.value ? 'checked' : '') + '> ' + esc(f.label) + '</label>';
  if (['lines','brackets','correction-lines','country-correction-lines'].includes(f.type)) {
    return '<div class="field"><span>' + esc(f.label) + '</span><div id="repeat-list" data-repeat="' + f.type + '">' +
      repeatRow(f.type) + '</div><button type="button" class="button secondary" data-add-row="' + f.type + '">' +
      icon('plus') + (f.type === 'lines' ? 'Add line' : f.type.includes('correction-lines') ? 'Add employee' : 'Add bracket') + '</button></div>';
  }
  let input;
  if (f.type === 'select') {
    input = '<select name="' + name + '"' + required + '>' + (f.optional ? '<option value="">None</option>' : '<option value="">Select…</option>') +
      (f.options || []).map(o => '<option value="' + esc(o[0]) + '" ' + (String(f.value) === String(o[0]) ? 'selected' : '') + '>' + esc(o[1]) + '</option>').join('') + '</select>';
  } else if (f.type === 'textarea' || f.type === 'json') {
    input = '<textarea name="' + name + '"' + required + '>' + esc(f.value) + '</textarea>';
  } else {
    input = '<input name="' + name + '" type="' + f.type + '" value="' + esc(f.value) + '"' +
      (f.type === 'password' ? ' autocomplete="' + (f.name === 'newPassword' ? 'new-password' : 'current-password') + '"' : '') +
      (f.type === 'number' ? ' step="any"' : '') + required + '>';
  }
  return '<label class="field"><span>' + esc(f.label) + '</span>' + input + '</label>';
}
function repeatRow(type) {
  if (type === 'country-correction-lines') return '<div class="line-editor"><label class="field">Employee<select data-part="employeeId" required><option value="">Select…</option>' +
    (currentForm?.spec?.employeeOptions || []).map(o => '<option value="' + esc(o[0]) + '">' + esc(o[1]) + '</option>').join('') + '</select></label>' +
    ['taxableWageDelta','nonTaxableWageDelta','otherDeductionDelta'].map((k,i) => '<label class="field">' +
      ['Taxable wage change','Non-taxable wage change','Other deduction change'][i] +
      '<input data-part="' + k + '" type="number" step="any" value="0" required></label>').join('') +
    (currentForm?.spec?.country === 'VN' ? '<label class="field">Corrected insurance salary (leave blank to retain)<input data-part="vietnamInsuranceSalary" type="number" min="0" step="1"></label>' : '') +
    '<button type="button" class="text-button" data-remove-row>Remove</button></div>';
  if (type === 'correction-lines') return '<div class="line-editor"><label class="field">Employee<select data-part="employeeId" required><option value="">Select…</option>' +
    peopleOptions().map(o => '<option value="' + esc(o[0]) + '">' + esc(o[1]) + '</option>').join('') + '</select></label>' +
    ['grossDelta','taxDelta','insuranceDelta','otherDeductionDelta'].map((k,i) => '<label class="field">' +
      ['Gross change','Tax change','Insurance change','Other deduction change'][i] + '<input data-part="' + k + '" type="number" step="0.01" value="0" required></label>').join('') +
    '<button type="button" class="text-button" data-remove-row>Remove</button></div>';
  if (type === 'lines') return '<div class="line-editor"><label class="field">Description<input data-part="description" required></label>' +
    '<label class="field">Quantity<input data-part="quantity" type="number" step="any" min="0.01" value="1" required></label>' +
    '<label class="field">Unit price<input data-part="unitPrice" type="number" step="any" min="0" required></label>' +
    '<button type="button" class="text-button" data-remove-row>Remove line</button></div>';
  return '<div class="line-editor"><label class="field">Upper limit (blank for final bracket)<input data-part="upTo" type="number" step="any" min="0"></label>' +
    '<label class="field">Rate (0–1)<input data-part="rate" type="number" step="any" min="0" max="1" value="0" required></label>' +
    '<button type="button" class="text-button" data-remove-row>Remove bracket</button></div>';
}
function readForm(spec) {
  const form = $('dialog-form'), data = {...(spec.fixed || {})};
  for (const f of spec.fields) {
    if (['lines','brackets','correction-lines','country-correction-lines'].includes(f.type)) {
      data[f.name] = [...$('repeat-list').querySelectorAll('.line-editor')].map(row => {
        const get = part => row.querySelector('[data-part="' + part + '"]').value;
        if (f.type === 'country-correction-lines') return {employeeId:get('employeeId'),
          taxableWageDelta:Number(get('taxableWageDelta')),nonTaxableWageDelta:Number(get('nonTaxableWageDelta')),
          otherDeductionDelta:Number(get('otherDeductionDelta')),
          vietnamInsuranceSalary:row.querySelector('[data-part="vietnamInsuranceSalary"]')?.value ? Number(get('vietnamInsuranceSalary')) : null};
        if (f.type === 'correction-lines') return {employeeId:get('employeeId'),grossDelta:Number(get('grossDelta')),
          taxDelta:Number(get('taxDelta')),insuranceDelta:Number(get('insuranceDelta')),otherDeductionDelta:Number(get('otherDeductionDelta'))};
        return f.type === 'lines' ? {description:get('description'),quantity:Number(get('quantity')),unitPrice:Number(get('unitPrice'))} :
          {upTo:get('upTo') === '' ? null : Number(get('upTo')),rate:Number(get('rate'))};
      });
    } else {
      const el = form.elements.namedItem(f.name);
      data[f.name] = f.type === 'json' ? JSON.parse(el.value) : f.type === 'checkbox' ? el.checked : f.type === 'number' ? Number(el.value) :
        f.optional && !el.value ? null : el.value;
    }
  }
  return data;
}
let submitDialog = null, currentForm = null, balanceRecovery = null;
function showDialog(title,content,submitLabel,handler) {
  $('dialog-title').textContent = title;
  $('dialog-content').innerHTML = content;
  $('dialog-error').hidden = true;
  $('dialog-submit').hidden = !handler;
  $('dialog-submit').textContent = submitLabel || 'Save';
  $('dialog-cancel').textContent = handler ? 'Cancel' : 'Close';
  submitDialog = handler;
  if (!$('dialog').open) $('dialog').showModal();
}
function openForm(action, item) {
  if (!forms[action] || !can(action)) return;
  if (!['company','password'].includes(action) && !state.companyId) { openForm('company'); return; }
  const spec = forms[action](item);
  currentForm = {action,spec};
  balanceRecovery = null;
  const content = (spec.confirm ? '<p class="subtle">' + esc(spec.confirm) + '</p>' : '') + spec.fields.map(fieldHtml).join('');
  showDialog(spec.title,content,spec.confirm ? 'Confirm' : 'Save',async () => {
    const data = readForm(spec);
    const path = (spec.global || spec.standalone ? '' : base()) + (typeof spec.path === 'function' ? spec.path(data) : spec.path);
    const body = spec.query || spec.noBody || !spec.fields.length ? undefined : spec.body ? spec.body(data) : data;
    const result = await request(spec.query ? path + '?' + new URLSearchParams(data) : path,spec.method || 'POST',body);
    $('dialog').close();
    toast('Changes saved.');
    if (spec.standalone) return;
    if (spec.global) { await loadCompanies(result.id); navigate('overview'); }
    else if (spec.reloadCompanies) { await loadCompanies(result.id); navigate(spec.page); }
    else {
      if (spec.tab) state.tab[spec.page] = spec.tab;
      navigate(spec.page);
      await loadCompanyData();
      if (spec.done) spec.done(result);
      if (action === 'credit' && item?.returnTo) openForm('leave-request',item.returnTo);
    }
  });
}
const labels = {
  fullName:'Full name',workEmail:'Work email',jobTitle:'Job title',startDate:'Start date',endDate:'End date',
  managerId:'Manager',employeeId:'Employee',leaveTypeId:'Leave type',payComponentId:'Component',clientId:'Client',
  invoiceId:'Invoice',payRunId:'Pay run',monthlyBase:'Monthly base',effectiveFrom:'Effective from',
  effectiveTo:'Effective to',insuranceRate:'Insurance rate',bracketsJson:'Tax brackets',totalGross:'Total gross',
  totalNet:'Total net',amountPaid:'Amount paid',createdAt:'Created',generatedAt:'Generated',paidAt:'Paid at',
  periodStart:'Period start',periodEnd:'Period end',payDate:'Pay date',unitPrice:'Unit price',
  issueDate:'Issue date',dueDate:'Due date',decisionComment:'Decision comment',monthlyAccrual:'Monthly accrual',
  maximumBalance:'Maximum balance',baseAmount:'Base amount',lastSignInAt:'Last sign-in'
};
function displayValue(key,value,currency) {
  if (value === null || value === undefined || value === '') return '—';
  if (key === 'taxDetailJson') {
    try {
      const s = JSON.parse(value);
      return 'Gross-up ' + esc(money(s.GrossUp,currency)) + (s.Items || []).map(t =>
        '<div>' + esc(t.Name) + ' · Employee ' + esc(money(t.Employee,currency)) +
        ' · Employer ' + esc(money(t.Employer,currency)) + '</div>').join('');
    } catch { return 'Tax breakdown unavailable'; }
  }
  if (key === 'countryReviewJson') {
    try {
      const p = JSON.parse(value).Profile;
      return esc(p.Country + ' · ' + p.Currency + ' · ' + p.ReviewReference);
    } catch { return 'Review unavailable'; }
  }
  if (key === 'employeeId' || key === 'managerId') return esc(employeeName(value));
  if (key === 'leaveTypeId') return esc(typeName(value));
  if (key === 'clientId') return esc(clientName(value));
  if (key === 'payComponentId') return esc(lookup('pay-components',value)?.name || value);
  if (key === 'invoiceId') return esc(lookup('invoices',value)?.number || value);
  if (key === 'payRunId') {
    const r = lookup('pay-runs',value);
    return r ? fmtDate(r.periodStart) + ' – ' + fmtDate(r.periodEnd) : esc(value);
  }
  if (key.endsWith('Date') || key.endsWith('At') || key.startsWith('effective') || key.startsWith('period')) return fmtDate(value);
  if (key === 'status') return badge(value);
  if (key === 'bracketsJson') {
    try { return esc(JSON.parse(value).map(b => (b.UpTo ?? b.upTo ?? '∞') + ' @ ' + ((b.Rate ?? b.rate)*100).toFixed(2) + '%').join(', ')); }
    catch { return esc(value); }
  }
  if (['gross','net','deductions','tax','insurance','earnings','baseAmount','totalGross','totalNet','monthlyBase',
    'amount','total','amountPaid','unitPrice'].includes(key) && typeof value === 'number') return esc(money(value,currency));
  if (typeof value === 'boolean') return value ? 'Yes' : 'No';
  return esc(value);
}
function detailActions(key,x) {
  const a = [];
  if (key === 'accounts') a.push(['accountEdit','Change access'],...(x.id === state.user?.id ? [] : [['accountReset','Reset password'],['accountRemove','Remove access']]));
  if (key === 'employees') a.push(['employee','Edit employee'],['end','Set end date']);
  if (key === 'us-tax-policies') a.push(['usPolicy','Edit policy']);
  if (key === 'employee-tax-profiles') a.push(['taxProfile','Edit tax profile']);
  if (key === 'country-payroll-profiles') a.push(['countryProfile','Edit country profile']);
  if (key === 'vietnam-tax-policies') a.push(['vnPolicy','Edit Vietnam policy']);
  if (key === 'leave-requests' && x.status === 'Pending') a.push(['approve','Approve'],['reject','Reject'],['cancel','Cancel request']);
  if (key === 'pay-runs' && x.status === 'Review') a.push(['approveRun','Approve run']);
  if (key === 'pay-runs' && x.status === 'Approved') a.push(['finalise','Finalise run']);
  if (key === 'pay-runs' && ['Review','Approved'].includes(x.status)) a.push(['cancelRun','Cancel run']);
  if (key === 'pay-runs' && x.status === 'Finalised' && (x.usTaxYear || x.payrollCountry === 'VN')) a.push(['taxPayment','Record tax payment'],['taxLiabilities','View tax liabilities']);
  if (key === 'pay-runs' && x.status === 'Finalised' && !x.correctionOfId && !x.usTaxYear && !x.payrollCountry) a.push(['correction','Create correction']);
  if (key === 'pay-runs' && x.status === 'Finalised' && !x.correctionOfId && x.payrollCountry) a.push(['countryCorrection','Correct country run']);
  if (key === 'invoices' && x.status === 'Draft') a.push(['send','Mark as sent']);
  if (key === 'invoices' && ['Sent','PartiallyPaid'].includes(x.status)) a.push(['payment','Record payment']);
  return a.filter(([action]) => can(action === 'taxLiabilities' ? 'taxPayment' : action)).map(([action,label]) => '<button class="button secondary" data-action="' + action + '" data-key="' + esc(key) +
    '" data-id="' + esc(x.id) + '">' + esc(label) + '</button>').join('');
}
function showDetail(key,id) {
  const item = lookup(key,id);
  if (!item) return;
  const title = (sections.employees.tabs.concat(sections.leave.tabs,sections.payroll.tabs,sections.invoicing.tabs,sections.accounts.tabs)
    .find(t => t[0] === key)?.[1] || columns[key]?.[0]?.[0] || 'Record') + ' details';
  const detail = '<div class="details">' + Object.entries(item).filter(([k]) => !['id','tenantId','taxInputsJson'].includes(k))
    .map(([k,v]) => '<div class="detail-row"><span>' + esc(labels[k] || k.replace(/([A-Z])/g,' $1').replace(/^./,c => c.toUpperCase())) +
      '</span><strong>' + displayValue(k,v,recordCurrency(item)) + '</strong></div>').join('') + '</div>';
  let related = '';
  if (key === 'pay-runs' && role() !== 'Employee') {
    const lines = rows('pay-lines').filter(x => x.payRunId === id);
    related = '<h3>Employee breakdown</h3>' + (lines.length ? renderTable('pay-lines',lines) : '<p class="subtle">No lines found.</p>');
  }
  if (key === 'employees') {
    const history = rows('employee-history').filter(x => x.employeeId === id);
    related = '<h3>Employment history</h3>' + (history.length ? history.map(h => '<p class="subtle">' + esc(h.change) + ' · ' + fmtDate(h.recordedAt) + '</p>').join('') : '<p class="subtle">No changes recorded yet.</p>');
  }
  if (key === 'invoices') {
    const lines = rows('invoice-lines').filter(x => x.invoiceId === id);
    const payments = rows('payments').filter(x => x.invoiceId === id);
    related = '<h3>Invoice lines</h3>' + (lines.length ? renderTable('invoice-lines',lines) : '<p class="subtle">No lines found.</p>') +
      '<h3>Payments</h3>' + (payments.length ? renderTable('payments',payments) : '<p class="subtle">No payments recorded.</p>');
  }
  const actions = detailActions(key,item);
  const print = key === 'payslips' ? '<a class="button secondary" href="' + base() + '/payslips/' + esc(id) + '/pdf" download>' + icon('download') + 'Download PDF</a><button class="button secondary" data-print="' + esc(id) + '">Print</button>' : '';
  showDialog(title,detail + related + (actions || print ? '<div class="row-actions">' + actions + print + '</div>' : ''),null,null);
}
function showTemporaryPassword(result) {
  if (!result.temporaryPassword) { toast('Access added. They can use their existing password.'); return; }
  showDialog('Temporary password','<p class="subtle">Give this to ' + esc(result.email) +
    ' privately. It is shown only once, and they choose their own password when they first sign in.</p><div class="secret">' +
    esc(result.temporaryPassword) + '</div>',null,null);
}
function showAccount() {
  showDialog('Your account','<div class="details">' + [['Name',state.user.fullName],['Email',state.user.email],['Role',roleName() || 'None']].map(([a,b]) =>
    '<div class="detail-row"><span>' + a + '</span><strong>' + esc(b) + '</strong></div>').join('') + '</div><div class="row-actions">' +
    '<button type="button" class="button secondary" data-action="password">Change password</button>' +
    '<button type="button" class="button secondary" data-action="sign-out">Sign out</button></div>',null,null);
}
const signInViews = {
  signin: {title:'Sign in',text:'Use the email and password for your payroll account.',submit:'Sign in',path:'/api/auth/sign-in',
    fields:[['email','Email','email','username'],['password','Password','password','current-password']]},
  setup: {title:'Create the first administrator',text:'This account manages every company and adds everyone else.',submit:'Create account',path:'/api/auth/setup',
    fields:[['fullName','Full name','text','name'],['email','Email','email','username'],['password','Password (at least 12 characters)','password','new-password']]},
  password: {title:'Choose your password',text:'Replace the temporary password you were given.',submit:'Save password',path:'/api/auth/password',
    fields:[['currentPassword','Temporary password','password','current-password'],['newPassword','New password (at least 12 characters)','password','new-password']]},
  retry: {title:'Payroll is unavailable',text:'The server could not be reached.',submit:'Try again',fields:[]}
};
let signInView = null;
function showSignIn(name,message='',needsCode=false) {
  const view = signInView = signInViews[name];
  const fields = needsCode ? [...view.fields,['setupCode','Setup code (shown in the server log)','text','off']] : view.fields;
  $('shell').hidden = true; $('sign-in').hidden = false;
  if ($('dialog').open) $('dialog').close();
  $('sign-in-content').innerHTML = '<div><h1>' + esc(view.title) + '</h1><p class="subtle">' + esc(view.text) + '</p></div>' +
    fields.map(([id,label,type,complete]) => '<label class="field"><span>' + esc(label) + '</span><input name="' + id + '" type="' + type +
      '" autocomplete="' + complete + '" required></label>').join('');
  $('sign-in-submit').textContent = view.submit;
  $('sign-in-submit').hidden = false;
  $('sign-in-leave').hidden = name !== 'password';
  $('sign-in-error').textContent = message;
  $('sign-in-error').hidden = !message;
  $('sign-in-content').querySelector?.('input')?.focus();
}
// Clears everything loaded for the last person, so nothing of theirs stays on a shared computer's screen.
function signedOut(message) {
  state.generation++;
  Object.assign(state,{user:null,companies:[],companyId:'',data:{},report:null,portalEmployee:'',search:'',error:'',loading:true});
  submitDialog = currentForm = balanceRecovery = null;
  for (const id of ['main','dialog-content','navigation','company-select']) $(id).innerHTML = '';
  document.getElementById('print-sheet')?.remove?.();
  showSignIn('signin',message);
}
async function signOut() {
  try { await request('/api/auth/sign-out','POST'); } catch (e) { toast(e.message); return; }
  signedOut('');
}
async function enter(user) {
  state.user = user;
  if (user.mustChangePassword) { showSignIn('password'); return; }
  $('sign-in-content').innerHTML = '';
  $('sign-in').hidden = true; $('shell').hidden = false;
  await loadCompanies();
}
async function start() {
  try {
    const status = await request('/api/auth/status');
    if (status.user) await enter(status.user);
    else showSignIn(status.needsSetup ? 'setup' : 'signin','',status.needsSetupCode);
  } catch (e) { showSignIn('retry',e.message); }
}
function printPayslip(id) {
  const slip = lookup('payslips',id);
  if (!slip) return;
  const run = lookup('pay-runs',slip.payRunId);
  let sheet = $('print-sheet');
  if (!sheet) { sheet = document.createElement('section'); sheet.id = 'print-sheet'; document.body.appendChild(sheet); }
  sheet.innerHTML = '<h1>' + esc(company()?.name || 'Payroll') + '</h1><h2>Payslip</h2><p>' + esc(employeeName(slip.employeeId)) +
    '</p><p>' + (run ? fmtDate(run.periodStart) + ' – ' + fmtDate(run.periodEnd) : '') + '</p><hr>' +
    '<p>Gross: ' + esc(money(slip.gross,run?.currency)) + '</p><p>Deductions: ' + esc(money(slip.deductions,run?.currency)) +
    '</p><h2>Net: ' + esc(money(slip.net,run?.currency)) + '</h2><p>Generated ' + fmtDate(slip.generatedAt) + '</p>';
  window.print();
}
$('dialog-form').addEventListener('submit',async e => {
  e.preventDefault();
  if (!submitDialog) return;
  const button = $('dialog-submit');
  button.disabled = true; $('dialog-error').hidden = true;
  try { await submitDialog(); }
  catch (err) {
    $('dialog-error').textContent = err.message || 'Could not save changes.';
    if (err.code === 'insufficient_leave_balance' && can('credit') && currentForm?.action === 'leave-request') {
      const draft = readForm(currentForm.spec);
      balanceRecovery = {employeeId:err.details.employeeId,leaveTypeId:err.details.leaveTypeId,returnTo:draft};
      $('dialog-error').insertAdjacentHTML('beforeend',' <button type="button" class="text-button" data-action="recover-credit">Add leave days</button>');
    }
    $('dialog-error').hidden = false;
  }
  finally { button.disabled = false; }
});
$('sign-in-form').addEventListener('submit',async e => {
  e.preventDefault();
  const button = $('sign-in-submit');
  button.disabled = true; $('sign-in-error').hidden = true;
  try {
    if (!signInView.path) await start();
    else await enter(await request(signInView.path,'POST',Object.fromEntries(new FormData(e.target))));
  } catch (err) {
    $('sign-in-error').textContent = err.message || 'Could not sign in.';
    $('sign-in-error').hidden = false;
  } finally { button.disabled = false; }
});
$('sign-in-leave').addEventListener('click',signOut);
$('account-button').addEventListener('click',showAccount);
$('dialog-close').addEventListener('click',() => $('dialog').close());
$('dialog-cancel').addEventListener('click',() => $('dialog').close());
$('company-select').addEventListener('change',e => selectCompany(e.target.value));
$('new-company').addEventListener('click',() => openForm('company'));
$('menu-button').addEventListener('click',() => { $('sidebar').classList.add('open'); $('nav-scrim').classList.add('open'); });
$('nav-scrim').addEventListener('click',() => { $('sidebar').classList.remove('open'); $('nav-scrim').classList.remove('open'); });
document.addEventListener('input',e => {
  if (e.target.id === 'table-search') {
    state.search = e.target.value;
    $('table-content').innerHTML = tableContent(currentKey());
  }
});
document.addEventListener('change',e => {
  if (e.target.id === 'portal-employee') { state.portalEmployee = e.target.value; render(); }
});
document.addEventListener('click',e => {
  const target = e.target.closest('button');
  if (!target) return;
  const d = target.dataset;
  if (d.month) {
    const dte = new Date(state.calendarMonth + '-01T12:00:00');
    dte.setMonth(dte.getMonth() + Number(d.month));
    state.calendarMonth = dte.getFullYear() + '-' + String(dte.getMonth()+1).padStart(2,'0'); render(); return;
  }
  if (d.action === 'portal-request') { openForm('leave-request',{employeeId:state.portalEmployee}); return; }
  if (d.goTab) { state.tab.payroll = d.goTab; navigate('payroll'); return; }
  if (d.nav) { navigate(d.nav); return; }
  if (d.tab) { state.tab[state.page] = d.tab; state.search = ''; render(); return; }
  if (d.company) { selectCompany(d.company); return; }
  if (d.detail) { showDetail(d.key,d.detail); return; }
  if (d.print) { printPayslip(d.print); return; }
  if (d.addRow) { $('repeat-list').insertAdjacentHTML('beforeend',repeatRow(d.addRow)); return; }
  if (d.removeRow !== undefined) {
    const list = $('repeat-list');
    if (list.querySelectorAll('.line-editor').length > 1) target.closest('.line-editor').remove();
    return;
  }
  if (d.action === 'taxLiabilities') {
    const currency = lookup('pay-runs',d.id)?.currency;
    request(base() + '/pay-runs/' + encodeURIComponent(d.id) + '/tax-liabilities').then(items => {
      showDialog('Tax liabilities', '<div class="details">' + items.map(t =>
        '<div class="detail-row"><span>' + esc(t.name) + ' (' + esc(t.taxCode) + ')</span><strong>' +
        esc(money(t.outstanding,currency)) + ' outstanding · ' + esc(money(t.paid,currency)) + ' paid</strong></div>' +
        '<p class="subtle">Employee ' + esc(money(t.employee,currency)) + ' · Employer ' + esc(money(t.employer,currency)) + '</p>'
      ).join('') + '</div>', 'Close', null);
    }).catch(e => toast(e.message));
    return;
  }
  if (d.action === 'sign-out') { signOut(); return; }
  if (d.action === 'reload') { loadCompanies(state.companyId); return; }
  if (d.action === 'recover-credit' && balanceRecovery) { const recovery = balanceRecovery; openForm('credit',recovery); return; }
  if (d.action) openForm(d.action,d.id ? lookup(d.key,d.id) : undefined);
});
window.addEventListener('hashchange',() => { if (state.user) navigate(location.hash.slice(1)); });
$('note-icon').innerHTML = icon('layers');
$('company-icon').innerHTML = icon('building');
$('new-company').innerHTML = icon('plus');
$('menu-button').innerHTML = icon('menu');
$('crumb-icon').innerHTML = icon('chevron');
$('dialog-close').innerHTML = icon('close');
state.page = nav.some(n => n[0] === location.hash.slice(1)) ? location.hash.slice(1) : 'overview';
start();
