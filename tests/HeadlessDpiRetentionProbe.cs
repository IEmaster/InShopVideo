using System;
using System.Threading;
using Steamworks;
class HtmlDpiProbe {
 static CallResult<HTML_BrowserReady_t> ready;static Callback<HTML_StartRequest_t> start;static Callback<HTML_ChangedTitle_t> title;static Callback<HTML_NeedsPaint_t> paint;
 static HHTMLBrowser browser;static bool measured,clicked,painted;
 static bool retained, requested; static DateTime hiddenAt;
 static int Main(){Environment.SetEnvironmentVariable("SteamAppId","4348910");Environment.SetEnvironmentVariable("SteamGameId","4348910");if(!SteamAPI.Init())return 2;try{if(!SteamHTMLSurface.Init())return 3;
 start=Callback<HTML_StartRequest_t>.Create(v=>SteamHTMLSurface.AllowStartRequest(v.unBrowserHandle,true));
 title=Callback<HTML_ChangedTitle_t>.Create(v=>{if(v.pchTitle!=null&&(v.pchTitle.StartsWith("DPI:")||v.pchTitle.StartsWith("CLICK:")||v.pchTitle.StartsWith("RETAINED:"))){Console.WriteLine(v.pchTitle);if(v.pchTitle.StartsWith("DPI:"))measured=true;else if(v.pchTitle.StartsWith("CLICK:"))clicked=true;else retained=v.pchTitle=="RETAINED:12345:800x450";}});
 paint=Callback<HTML_NeedsPaint_t>.Create(v=>{if(!painted){Console.WriteLine("PAINT:"+v.unWide+"x"+v.unTall+" scale="+v.flPageScale);painted=true;}});
 ready=CallResult<HTML_BrowserReady_t>.Create((v,io)=>{if(io)return;browser=v.unBrowserHandle;SteamHTMLSurface.SetSize(browser,1600,900);SteamHTMLSurface.SetDPIScalingFactor(browser,2);var html="<html><body style='margin:0;background:#234'><script>setTimeout(function(){document.title='DPI:'+innerWidth+'x'+innerHeight+' dpr='+devicePixelRatio;},150);window.__videoMemory=12345;document.onclick=function(e){document.title='CLICK:'+e.clientX+','+e.clientY;};</script></body></html>";SteamHTMLSurface.LoadURL(browser,"data:text/html,"+Uri.EscapeDataString(html),null);});ready.Set(SteamHTMLSurface.CreateBrowser(null,null));
 var until=DateTime.UtcNow.AddSeconds(12);bool sent=false;while(DateTime.UtcNow<until&&!retained){SteamAPI.RunCallbacks();if(measured&&!sent){sent=true;SteamHTMLSurface.MouseMove(browser,800,450);SteamHTMLSurface.MouseDown(browser,EHTMLMouseButton.eHTMLMouseButton_Left);SteamHTMLSurface.MouseUp(browser,EHTMLMouseButton.eHTMLMouseButton_Left);}
 if(clicked&&!requested){requested=true;hiddenAt=DateTime.UtcNow;SteamHTMLSurface.SetBackgroundMode(browser,true);}
 if(requested&&(DateTime.UtcNow-hiddenAt).TotalMilliseconds>400){SteamHTMLSurface.SetBackgroundMode(browser,false);SteamHTMLSurface.ExecuteJavascript(browser,"document.title='RETAINED:'+window.__videoMemory+':'+innerWidth+'x'+innerHeight;");hiddenAt=DateTime.UtcNow.AddHours(1);}
 Thread.Sleep(15);}return measured&&clicked&&retained?0:4;
 }finally{if(browser.m_HHTMLBrowser!=0)SteamHTMLSurface.RemoveBrowser(browser);SteamHTMLSurface.Shutdown();SteamAPI.Shutdown();}}
}
