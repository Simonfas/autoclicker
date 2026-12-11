"use strict";
(() => {
  const language=document.documentElement.lang==="da"?"da":"en";
  const messages={"en":{"status":"The public source is available. There is no published stable binary release yet. Build from source using the instructions below.","statusLoading":"Checking published releases on GitHub…","statusUnavailable":"No published stable binary release found. Source code is available.","statusError":"Could not check releases. Visit GitHub Releases to see what is available.","statusRelease":"Latest stable release:","statusVerify":"Verify publisher signatures and SHA-256 before running downloaded files."},"da":{"status":"Kildekoden er offentlig. Der findes endnu ingen offentlig stabil binær udgivelse. Byg programmet fra kildekoden med vejledningen nedenfor.","statusLoading":"Tjekker offentliggjorte udgivelser på GitHub…","statusUnavailable":"Ingen offentlig stabil binær udgivelse fundet. Kildekoden er tilgængelig.","statusError":"Kunne ikke tjekke udgivelser. Se GitHub Releases for tilgængelige filer.","statusRelease":"Seneste stabile udgivelse:","statusVerify":"Kontrollér udgiverens signatur og SHA-256, før du kører hentede filer."}};
  const msg=messages[language];
  const repo="Simonfas/autoclicker";
  const status=document.getElementById("status");
  const files=document.getElementById("files");
  const source=document.getElementById("source");
  const assets=files?Array.from(files.querySelectorAll("[data-asset]")):[];
  const release=window.SF_RELEASE||{};
  function renderAssets(links){
    let count=0;
    for(const a of assets){
      const url=links[a.dataset.asset];
      a.hidden=!url;
      if(url){a.href=url;count++;}
      else a.removeAttribute("href");
    }
    if(files)files.hidden=count===0;
    if(source)source.classList.toggle("secondary",count>0);
    if(source)source.classList.toggle("primary",count===0);
    return count;
  }
  async function checkRelease(){
    if(!status)return;
    // A packaged offline website can include actual local release files.
    if(release.ready===true){
      const links={};
      for(const a of assets)links[a.dataset.asset]="downloads/"+a.dataset.asset;
      renderAssets(links);
      status.textContent=msg.statusRelease+" "+(release.version||"")+" — "+msg.statusVerify;
      return;
    }
    status.textContent=msg.statusLoading;
    try{
      const response=await fetch("https://api.github.com/repos/"+repo+"/releases/latest",{headers:{Accept:"application/vnd.github+json"}});
      if(response.status===404){status.textContent=msg.statusUnavailable;return;}
      if(!response.ok)throw Error("Release check failed");
      const data=await response.json();
      if(data.draft||data.prerelease||typeof data.tag_name!=="string"){status.textContent=msg.statusUnavailable;return;}
      const links={};
      const allowed=new Set(assets.map(a=>a.dataset.asset));
      for(const asset of (Array.isArray(data.assets)?data.assets:[])){
        if(!allowed.has(asset.name)||typeof asset.browser_download_url!=="string")continue;
        const url=new URL(asset.browser_download_url);
        if(url.origin==="https://github.com"&&url.pathname.startsWith("/"+repo+"/releases/download/")&&url.pathname.split("/").pop()===asset.name){links[asset.name]=url.href;}
      }
      const count=renderAssets(links);
      status.textContent=count?msg.statusRelease+" "+data.tag_name+" — "+msg.statusVerify:msg.statusUnavailable+" ("+data.tag_name+")";
    }catch(error){status.textContent=msg.statusError;}
  }
  const media=document.getElementById("media");
  if(media&&window.SF_MEDIA&&window.SF_MEDIA.ready===true){
    const img=media.querySelector("img");
    if(img){img.addEventListener("load",()=>{media.hidden=false;},{once:true});img.src=img.dataset.src;}
    const demo=document.getElementById("demo-link");
    if(demo)fetch(demo.href,{method:"HEAD"}).then(r=>{demo.hidden=!r.ok;}).catch(()=>{});
  }
  checkRelease();
})();

/* Native disclosure works without JS; enhance dismissal and the quick-nav state. */
(() => {
  const menu=document.getElementById("mobile-menu");
  if(menu){
    menu.addEventListener("click",event=>{if(event.target.closest("a"))menu.open=false;});
    document.addEventListener("click",event=>{if(menu.open&&!menu.contains(event.target))menu.open=false;});
    document.addEventListener("keydown",event=>{if(event.key==="Escape"&&menu.open){menu.open=false;menu.querySelector("summary").focus();}});
    const wide=window.matchMedia("(min-width:761px)");
    const closeWide=event=>{if(event.matches)menu.open=false;};
    if(wide.addEventListener)wide.addEventListener("change",closeWide);
    else if(wide.addListener)wide.addListener(closeWide);
  }
  const dock=document.querySelector(".mobile-dock");
  if(!dock)return;
  const links=Array.from(dock.querySelectorAll("a[href^='#']"));
  const setActive=id=>links.forEach(link=>{if(link.getAttribute("href")==="#"+id)link.setAttribute("aria-current","location");else link.removeAttribute("aria-current");});
  const targets=links.map(link=>document.getElementById(link.hash.slice(1))).filter(Boolean);
  let queued=false;
  function refresh(){
    queued=false;
    const edge=(document.querySelector(".site-header")?.getBoundingClientRect().bottom||0)+40;
    let active="top";
    for(const target of targets){if(target.getBoundingClientRect().top<=edge)active=target.id;}
    const download=document.getElementById("download");
    if(download&&download.getBoundingClientRect().bottom<edge)active="";
    setActive(active);
  }
  function schedule(){if(!queued){queued=true;requestAnimationFrame(refresh);}}
  addEventListener("scroll",schedule,{passive:true});
  addEventListener("resize",schedule,{passive:true});
  schedule();
})();
