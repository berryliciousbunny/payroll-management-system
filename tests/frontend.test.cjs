const test = require('node:test');
const assert = require('node:assert/strict');
const fs = require('node:fs');
const vm = require('node:vm');
const path = require('node:path');

async function workspace() {
  const elements = new Map();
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
      const key = url.split('?')[0].split('/').at(-1);
      const items = data[key] || [];
      const result = key === 'companies' ? [{id:'c1',name:'Example Company',currency:'USD'}] :
        {items,page:1,pageSize:100,totalCount:items.length};
      return {ok:true,text:async () => JSON.stringify(result)};
    },
    Intl, Date, URLSearchParams, setTimeout, clearTimeout
  });
  const source = fs.readFileSync(path.join(__dirname,'../src/Payroll.Api/wwwroot/app.js'),'utf8');
  vm.runInContext(source,context);
  await new Promise(resolve => setImmediate(resolve));
  return {run:code => vm.runInContext(code,context),element};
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
    assert.match(app.element('main').innerHTML,/Layout preview/);
  }
  assert.match(app.element('main').innerHTML,/Vietnam tax policies/);
});
