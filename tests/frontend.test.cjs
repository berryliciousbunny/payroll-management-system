const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');

async function workspace({role='Admin',user={id:'u1',fullName:'Vi Example',email:'vi@example.test',systemAdmin:true}} = {}) {
  const elements = new Map(), calls = [];
  function element(id) {
    if (!elements.has(id)) elements.set(id,{
      id, innerHTML:'', textContent:'', hidden:false, open:false,
      classList:{add(){},remove(){}}, addEventListener(){}, close(){this.open=false;},
      showModal(){this.open=true;}
    });
    return elements.get(id);
  }
  const data = {
    employees:[{id:'e1',number:1,fullName:'Alex Example',active:true,department:'Operations'}],
    'leave-types':[{id:'t1',name:'Annual'}],
    'leave-requests':[{id:'l1',employeeId:'e1',leaveTypeId:'t1',status:'Pending',createdAt:'2026-12-01'}],
    'pay-runs':[{id:'r1',periodStart:'2026-12-01',periodEnd:'2026-12-31',totalGross:5000,totalNet:4000,status:'Review'}],
    invoices:[], clients:[]
  };
  const context = vm.createContext({
    document:{getElementById:element,addEventListener(){}},
    window:{addEventListener(){},print(){}}, location:{hash:''},
    localStorage:{getItem(){return null;},setItem(){}},
    fetch:async url => {
      calls.push(url);
      const key = url.split('?')[0].split('/').at(-1);
      if (key === 'status') return {ok:true,text:async () => JSON.stringify({needsSetup:false,user})};
      if (key === 'my-workspace') return {ok:true,text:async () => JSON.stringify({employees:data.employees,leaveTypes:data['leave-types'],
        holidays:[],leaveBalances:[],leaveRequests:data['leave-requests'],payslips:[],payRuns:[]})};
      const items = data[key] || [];
      const result = key === 'companies' ? [{id:'c1',name:'Example Company',currency:'USD',role}] :
        {items,page:1,pageSize:100,totalCount:items.length};
      return {ok:true,text:async () => JSON.stringify(result)};
    },
    Intl, Date, URLSearchParams, setTimeout, clearTimeout
  });
  const source = fs.readFileSync(path.join(__dirname,'../src/Payroll.Api/wwwroot/app.js'),'utf8');
  vm.runInContext(source,context);
  await new Promise(resolve => setImmediate(resolve));
  return {run:code => vm.runInContext(code,context),element,calls};
}

test('overview renders loaded company and metrics',async () => {
  const app = await workspace();
  assert.match(app.element('main').innerHTML,/Example Company/);
  assert.match(app.element('main').innerHTML,/Payroll summary/);
  assert.match(app.element('main').innerHTML,/Alex Example/);
});
test('each workspace section renders its records and tabs',async () => {
  const app = await workspace();
  for (const page of ['employees','leave','payroll','invoicing','settings']) {
    app.run("navigate('" + page + "')");
    assert.ok(app.element('main').innerHTML.length > 100);
    assert.equal(app.run('state.page'),page);
  }
});
test('forms build options and action paths from loaded records',async () => {
  const app = await workspace();
  assert.equal(app.run("forms['leave-request']().fields[0].options[0][1]"),'#1 · Alex Example');
  assert.equal(app.run("forms.approve({id:'l1'}).path"),'/leave-requests/l1/decision');
  assert.equal(app.run("forms.accrue().path({employeeId:'e1',leaveTypeId:'t1',month:'2026-12-01'})"),
    '/leave-balances/e1/t1/accrue?month=2026-12-01');
  app.run("openForm('employee',lookup('employees','e1'))");
  assert.match(app.element('dialog-content').innerHTML,/Alex Example/);
  assert.equal(app.element('dialog').open,true);
});
test('pay run details include employee breakdown',async () => {
  const app = await workspace();
  app.run("showDetail('pay-runs','r1')");
  assert.match(app.element('dialog-content').innerHTML,/Employee breakdown/);
  assert.match(app.element('dialog-content').innerHTML,/Approve run/);
});
test('country payroll forms expose review and contribution settings',async () => {
  const app = await workspace();
  assert.equal(app.run("forms.countryProfile().path"),'/country-payroll-profiles');
  assert.equal(app.run("forms.vnPolicy().path"),'/vietnam-tax-policies');
  app.run("openForm('countryProfile')");
  assert.match(app.element('dialog-content').innerHTML,/Accountant confirmed single-country coverage/);
  assert.match(app.element('dialog-content').innerHTML,/resident progressive withholding/);
  assert.equal(app.run("forms.run().fields[0].name"),'payrollCountry');
});
test('workspace layouts render their own views',async () => {
  const app = await workspace();
  for (const [page,heading] of [['portal','Employee workspace'],['employer','Employer dashboard'],['admin','Administration']]) {
    app.run("navigate('" + page + "')");
    assert.match(app.element('main').innerHTML,new RegExp(heading));
    assert.doesNotMatch(app.element('main').innerHTML,/Layout preview/);
  }
  assert.match(app.element('main').innerHTML,/Vietnam tax policies/);
});
test('unpaid leave rate form sends the chosen rule',async () => {
  const app = await workspace();
  app.run("navigate('settings')");
  assert.match(app.element('main').innerHTML,/Base pay only ÷ working days in the month/);
  const body = v => JSON.parse(app.run('JSON.stringify(forms.leaveRate().body(' + JSON.stringify(v) + '))'));
  assert.deepEqual(body({dayCount:'month',customDays:null,payBasis:'base'}),{dayDivisor:null,includeAllowances:false});
  assert.deepEqual(body({dayCount:'26',customDays:'5',payBasis:'monthly'}),{dayDivisor:26,includeAllowances:true});
  assert.deepEqual(body({dayCount:'custom',customDays:'21.67',payBasis:'base'}),{dayDivisor:21.67,includeAllowances:false});
  assert.throws(() => body({dayCount:'custom',customDays:'',payBasis:'base'}),/from 1 to 31/);
});
test('departments and countries can have their own unpaid leave rate',async () => {
  const app = await workspace();
  const exceptions = [{id:'x1',department:'Operations',country:'',dayDivisor:22,includesAllowances:true},
    {id:'x2',department:'',country:'VN',dayDivisor:null,includesAllowances:false}];
  assert.deepEqual(JSON.parse(app.run('JSON.stringify(leaveRateTargets().map(o => o[0]))')),['department:Operations','country:US','country:VN']);
  const form = (item,v) => JSON.parse(app.run('JSON.stringify(forms.leaveException(' + JSON.stringify(item) + ').body(' + JSON.stringify(v) + '))'));
  const rate = {dayCount:'26',customDays:null,payBasis:'base'};
  assert.deepEqual(form(undefined,{target:'department:R&D: Labs',...rate}),{department:'R&D: Labs',dayDivisor:26,includeAllowances:false});
  assert.deepEqual(form(undefined,{target:'country:VN',...rate}),{country:'VN',dayDivisor:26,includeAllowances:false});
  assert.deepEqual(form(exceptions[0],rate),{department:'Operations',dayDivisor:26,includeAllowances:false});
  app.run("state.data['unpaid-leave-exceptions']=" + JSON.stringify(exceptions) + ";navigate('settings')");
  assert.deepEqual(JSON.parse(app.run('JSON.stringify(leaveRateTargets().map(o => o[0]))')),['country:US']);
  assert.match(app.element('main').innerHTML,/Operations.*Base pay plus allowances ÷ 22 days.*Vietnam.*Base pay only ÷ working days/);
  assert.match(app.element('main').innerHTML,/>Remove</);
});
test('employers see leave rates without buttons to change them',async () => {
  const app = await workspace({role:'Employer',user:{id:'u3',fullName:'Pat Example'}});
  app.run("state.data['unpaid-leave-exceptions']=[{id:'x1',department:'Operations',country:'',dayDivisor:22,includesAllowances:false}];navigate('settings')");
  assert.match(app.element('main').innerHTML,/÷ 22 days/);
  assert.doesNotMatch(app.element('main').innerHTML,/Add rate|Change rate|>Edit<|>Remove</);
});
test('theme follows the device until a choice is made and remembered',() => {
  const source = fs.readFileSync(path.join(__dirname,'../src/Payroll.Api/wwwroot/theme.js'),'utf8');
  const open = (saved,deviceDark) => {
    const root = {dataset:{}}, store = {'payroll-theme':saved}, listeners = {};
    const device = {matches:deviceDark,addEventListener(_,fn){listeners.device = fn;}};
    vm.runInNewContext(source,{
      document:{documentElement:root,querySelector(){return null;},addEventListener(name,fn){listeners[name] = fn;}},
      window:{matchMedia:() => device,addEventListener(){}},
      localStorage:{getItem:k => store[k] ?? null,setItem(k,v){store[k] = v;}}
    });
    return {root,store,device,listeners};
  };
  const page = open(null,false);
  assert.equal(page.root.dataset.theme,'light');
  page.device.matches = true; page.listeners.device();
  assert.equal(page.root.dataset.theme,'dark');
  page.listeners.click({target:{closest:() => null}});
  assert.equal(page.store['payroll-theme'],null);
  page.listeners.click({target:{closest:() => ({})}});
  assert.equal(page.root.dataset.theme,'light');
  assert.equal(page.store['payroll-theme'],'light');
  assert.equal(open('light',true).root.dataset.theme,'light');
  assert.equal(open('unexpected',true).root.dataset.theme,'dark');
});
test('signed-out visitors see only the sign-in form',async () => {
  const app = await workspace({user:null});
  assert.equal(app.element('shell').hidden,true);
  assert.equal(app.element('sign-in').hidden,false);
  assert.match(app.element('sign-in-content').innerHTML,/name="password"/);
  assert.deepEqual(app.calls,['/api/auth/status']);
});
test('a temporary password must be replaced before any data loads',async () => {
  const app = await workspace({user:{id:'u1',fullName:'New Person',mustChangePassword:true}});
  assert.equal(app.element('shell').hidden,true);
  assert.match(app.element('sign-in-content').innerHTML,/Choose your password/);
  assert.deepEqual(app.calls,['/api/auth/status']);
});
test('employees get only their own workspace and leave actions',async () => {
  const app = await workspace({role:'Employee',user:{id:'u2',fullName:'Alex Example'}});
  assert.equal(app.run('state.page'),'portal');
  assert.deepEqual(app.calls.slice(2),['/api/companies/c1/my-workspace']);
  assert.doesNotMatch(app.element('navigation').innerHTML,/Payroll|Reports|Administration/);
  app.run("navigate('payroll')");
  assert.equal(app.run('state.page'),'portal');
  app.run("showDetail('leave-requests','l1')");
  assert.match(app.element('dialog-content').innerHTML,/Cancel request/);
  assert.doesNotMatch(app.element('dialog-content').innerHTML,/>Approve</);
});
test('employers cannot open access or tax settings',async () => {
  const app = await workspace({role:'Employer',user:{id:'u3',fullName:'Pat Example'}});
  assert.doesNotMatch(app.element('navigation').innerHTML,/Sign-in access|Administration/);
  app.run("state.tab.payroll='us-tax-policies';navigate('payroll')");
  assert.doesNotMatch(app.element('main').innerHTML,/Set US tax policy/);
  app.run("state.tab.payroll='pay-runs';navigate('payroll')");
  assert.match(app.element('main').innerHTML,/Calculate pay run/);
});
test('signing out clears the loaded records',async () => {
  const app = await workspace();
  app.run("signedOut('')");
  assert.equal(app.element('main').innerHTML,'');
  assert.equal(app.run('Object.keys(state.data).length'),0);
  assert.equal(app.element('shell').hidden,true);
});
