// Run from a private QA directory using the same invite file as the Editor.
const fs = require('node:fs');
const { chromium } = require('playwright');
const random = () => require('node:crypto').randomUUID().replaceAll('-','');
(async()=>{
  const browser=await chromium.launch({executablePath:process.env.CHROME,headless:true});
  try {
    const page=await browser.newPage({viewport:{width:1280,height:1000}});
    page.on('websocket',socket=>socket.on('framereceived',({payload})=>{
      const m=JSON.parse(payload), r=m.payload;
      if(m.type==='WATCH_V2'){
        const v=r.vitals;
        console.log(new Date().toISOString(),m.type,m.seq,r.revision,r.distress,v?.act,v?.optional,v?.evidence,v?.device);
      }
    }));
    await page.goto(process.env.LIGHTHOUSE_API_URL+'/coastguard.html');
    await page.fill('#name','Watch'+random().slice(0,6));
    await page.fill('#pass',random()+'Z4');
    await page.click('button[value=register]');
    const end=Date.now()+160000;
    while(!fs.existsSync(process.env.WATCH_INVITE) && Date.now()<end)await page.waitForTimeout(500);
    await page.fill('#code',fs.readFileSync(process.env.WATCH_INVITE,'utf8'));
    await page.click('#join button');
    await page.waitForSelector('#respond:visible',{timeout:180000});
    await page.click('#log button');
    await page.fill('#text','Check the circuit before transferring fuel.');
    await page.click('#respond');
    await page.fill('#text','Standing by for equipment checks.');
    await page.click('#send button');
    await page.waitForSelector('#hint:enabled',{timeout:90000});
    await page.click('#guide');
    await page.click('#hint');
    await page.waitForTimeout(450);
    await page.screenshot({path:'watch.png'});
    await page.waitForTimeout(70000);
    await page.click('#depart');
  }finally{await browser.close();}
})().catch(e=>{console.error(e);process.exitCode=1});
