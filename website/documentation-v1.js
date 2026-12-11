"use strict";
(() => {
  const sidebar=document.querySelector(".doc-navigation");
  const desktop=window.matchMedia("(min-width:761px)");
  if(sidebar){
    const sync=()=>{sidebar.open=desktop.matches;};
    sync();
    if(desktop.addEventListener)desktop.addEventListener("change",sync);
    else if(desktop.addListener)desktop.addListener(sync);
  }
  const da=document.documentElement.lang==="da";
  for(const pre of document.querySelectorAll(".markdown-body pre")){
    if(!navigator.clipboard||!navigator.clipboard.writeText)continue;
    const code=pre.querySelector("code");
    if(!code)continue;
    const wrapper=document.createElement("div");
    wrapper.className="doc-code";
    const button=document.createElement("button");
    button.type="button";button.className="copy-code";
    const label=da?"Kopiér kode":"Copy code";
    button.textContent=label;
    button.addEventListener("click",async()=>{
      try{await navigator.clipboard.writeText(code.textContent);button.textContent=da?"Kopieret ✓":"Copied ✓";}
      catch{button.textContent=da?"Kunne ikke kopiere":"Could not copy";}
      setTimeout(()=>{button.textContent=label;},1800);
    });
    pre.parentNode.insertBefore(wrapper,pre);
    wrapper.append(button,pre);
  }
})();
