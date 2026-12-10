const { chromium } = require('playwright');
const path = require('path');

// Sizes commonly requested by the Unity Asset Store publisher portal.
// Verify the current required set in the portal before submitting.
const SIZES = [
  { name: 'key-art-860x389',   w: 860,  h: 389,  vars: { grid:'34px', gap:'34px', pad:'54px',  mark:'108px', name:'62px',  tag:'19px', tagw:'19ch', pill:'12px', ppad:'5px 13px', pgap:'9px',  tgap:'12px', pmt:'5px' } },
  { name: 'card-420x280',      w: 420,  h: 280,  stack: true, vars: { grid:'22px', sgap:'16px', pad:'26px', mark:'72px',  name:'40px',  tag:'14px', tagw:'24ch', pill:'10px', ppad:'4px 9px',  pgap:'6px',  tgap:'8px',  pmt:'3px' } },
  { name: 'cover-1950x1300',   w: 1950, h: 1300, stack: true, vars: { grid:'66px', sgap:'52px', pad:'120px', mark:'300px', name:'150px', tag:'46px', tagw:'26ch', pill:'27px', ppad:'12px 30px', pgap:'20px', tgap:'28px', pmt:'14px' } },
  { name: 'social-1200x630',   w: 1200, h: 630,  stack: true, vars: { grid:'44px', sgap:'34px', pad:'80px', mark:'170px', name:'96px',  tag:'30px', tagw:'30ch', pill:'18px', ppad:'8px 20px', pgap:'13px', tgap:'18px', pmt:'10px' } },
  { name: 'icon-160x160',      w: 160,  h: 160,  icon: true,  vars: { grid:'16px', gap:'0',  pad:'0',  mark:'120px', name:'0',    tag:'0',   tagw:'0',    pill:'0',  ppad:'0',        pgap:'0',   tgap:'0',   pmt:'0' } },
];

(async () => {
  const browser = await chromium.launch({ args: ['--no-sandbox'] });
  const out = [];
  for (const s of SIZES) {
    const page = await browser.newPage({ viewport: { width: s.w, height: s.h }, deviceScaleFactor: 1 });
    await page.goto('file://' + path.resolve(__dirname, 'keyart-template.html'), { waitUntil: 'load' });
    await page.evaluate(({ vars, stack, icon }) => {
      const root = document.documentElement;
      for (const [k, v] of Object.entries(vars)) root.style.setProperty('--' + k, v);
      if (stack) document.body.classList.add('stack');
      if (icon) document.body.classList.add('icon');
    }, s);
    await page.waitForTimeout(160);
    const file = path.resolve(__dirname, 'keyart', s.name + '.png');
    await page.screenshot({ path: file });
    out.push(`${s.name}.png  ${s.w}x${s.h}`);
    await page.close();
  }
  await browser.close();
  console.log(out.join('\n'));
})();
