"use strict";
const r=window.SF_RELEASE||{}, da=document.documentElement.lang==="da";
document.querySelectorAll('[data-version]').forEach(e=>e.textContent=r.version||(da?'udvikling':'development'));
if(r.ready){document.getElementById('files').hidden=false;document.getElementById('status').textContent=r.signed?(da?'Pakken er bygget med kodesignering. Kontrollér stadig udgiveren.':'Built with code signing. Verify the actual publisher.'):(da?'Denne pakke er ikke kodesigneret.':'This package is unsigned.');}
if(typeof r.repository==='string'&&/^[A-Za-z0-9][A-Za-z0-9-]{0,38}\/[A-Za-z0-9_.-]{1,100}$/.test(r.repository)&&!r.repository.endsWith('/.')&&!r.repository.endsWith('/..')){const a=document.getElementById('repo');a.href='https://github.com/'+r.repository;a.hidden=false;}
const media=document.getElementById('media');if(media&&window.SF_MEDIA&&window.SF_MEDIA.ready){const img=media.querySelector('img');img.src=img.dataset.src;media.hidden=false;}
