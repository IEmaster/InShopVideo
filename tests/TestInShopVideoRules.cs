using System;
using System.Linq;
using InShopVideo;
class VideoRulesTests
{
    static int count;
    static void Check(bool value,string label) { if(!value)throw new Exception(label);count++; }
    static void Main()
    {
        string parsed;
        foreach(var url in new[]{"https://www.douyin.com/","https://www.bilibili.com/","https://b23.tv/abc","https://example.org/video?q=1","http://localhost:8080/","https://127.0.0.1:8443/","https://www.douyin.com/search/游戏"," https://www.douyin.com/video/123?p=2 ","example.org","www.bilibili.com"})
            Check(Rules.TryVideoUrl(url,out parsed)&&new Uri(parsed).IsAbsoluteUri,"arbitrary web address accepted "+url);
        foreach(var url in new[]{null,"","   ","file:///C:/Windows/win.ini","javascript:alert(1)","data:text/html,test","https://","not a valid address"})
            Check(!Rules.TryVideoUrl(url,out parsed),"invalid or nonweb URL rejected");
        Check(Rules.TryVideoUrl("example.org",out parsed)&&parsed=="https://example.org/","bare domain uses HTTPS");
        Check(Rules.TryVideoUrl("http://localhost:8080/video?q=1",out parsed)&&parsed=="http://localhost:8080/video?q=1","HTTP port and query preserved");
        Check(Rules.AllowNavigation("https://passport.douyin.com/login")&&Rules.AllowNavigation("https://captcha.example.org/")&&Rules.AllowNavigation("about:blank")&&Rules.AllowNavigation("http://site.example:8080/"),"web redirects unrestricted by domain or port");
        foreach(var url in new[]{"file:///tmp/test","javascript:alert(1)","data:text/html,evil",null})Check(!Rules.AllowNavigation(url),"nonweb navigation blocked");
        Check(Rules.RememberUrl("https://passport.douyin.com/login?code=secret")==null,"no saved passport login");
        Check(Rules.RememberUrl("https://www.douyin.com/oauth/authorize?token=secret")==null,"no saved OAuth transit");
        Check(Rules.RememberUrl("https://www.douyin.com/video/123?p=2&t=3&access_token=secret#private")=="https://www.douyin.com/video/123?p=2&t=3","only public playback parameters remembered");
        Check(Rules.RememberUrl("https://www.douyin.com/?modal_id=123&ticket=secret")=="https://www.douyin.com/?modal_id=123","Douyin video identifier survives without ticket");
        Check(Rules.Characters("A中文😀\b\r\t").SequenceEqual(new uint[]{65,0x4e2d,0x6587,0x1f600}),"Unicode text commits exactly once without key controls");
        Check(!Rules.Characters("\ud800\udc00").SequenceEqual(new uint[]{0xd800,0xdc00}),"surrogate pair stays one codepoint");
        Check(!Rules.Characters("\ud800x\udc00").Any(c=>c>=0xd800&&c<=0xdfff),"unpaired surrogates are not forwarded");
        Check(!Rules.Characters(null).Any(),"null input empty");
        Check(Rules.ValidFrame(1600,1000,new IntPtr(1)),"maximum BGRA frame accepted");
        Check(!Rules.ValidFrame(0,450,new IntPtr(1))&&!Rules.ValidFrame(800,0,new IntPtr(1))&&!Rules.ValidFrame(800,450,IntPtr.Zero),"empty frame ignored");
        Check(!Rules.ValidFrame(uint.MaxValue,1000,new IntPtr(1))&&!Rules.ValidFrame(3841,450,new IntPtr(1)),"oversized frame cannot allocate or overflow");
        Check(Rules.BrowserX(0,800)==0&&Rules.BrowserX(1,800)==799&&Rules.BrowserY(1,450)==0&&Rules.BrowserY(0,450)==449,"browser origin top left and UV vertical flip");
        Check(Rules.BrowserX(-1,800)==0&&Rules.BrowserY(-1,450)==449,"drag coordinates stay within surface");
        for(int bits=0;bits<128;bits++){
            bool enabled=(bits&1)!=0,visible=(bits&2)!=0,inside=(bits&4)!=0,confirm=(bits&8)!=0,capture=(bits&16)!=0,web=(bits&32)!=0,address=(bits&64)!=0;
            bool actual=Rules.BlockInput(enabled,visible,inside,confirm,capture,web,address);
            Check(actual==(enabled&&visible&&(inside||confirm||capture||web||address)),"input shield state "+bits);
        }
        Check(Rules.Clamp(-20,Rules.MinWidth,Rules.MaxWidth)==Rules.MinWidth&&Rules.Clamp(99999,Rules.MinWidth,Rules.MaxWidth)==Rules.MaxWidth,"window bounds clamped");
        int w,h;
        Rules.RenderSize(1600,900,8192,out w,out h); Check(w==1600&&h==900,"4K canvas doubled viewport retains native pixels");
        Rules.RenderSize(800,450,8192,out w,out h); Check(w==800&&h==450,"1080p viewport has no unnecessary supersampling");
        Rules.RenderSize(3840,2160,8192,out w,out h); Check(w==3840&&h==2160&&Rules.ValidFrame((uint)w,(uint)h,new IntPtr(1)),"full 4K frame accepted");
        Rules.RenderSize(7680,4320,8192,out w,out h); Check(w==3840&&h==2160,"8K input constrained proportionally");
        Rules.RenderSize(3000,2000,2048,out w,out h); Check(w==2048&&h<=1366,"hardware texture limit respected without aspect distortion");
        Rules.RenderSize(0,0,8192,out w,out h); Check(w==1&&h==1,"unlaid out viewport bounded");
        Check(Rules.BrowserX(0.5f,1600)==800&&Rules.BrowserY(0.5f,900)==450,"DPR2 physical pointer center maps to CSS center via Steam");
        Console.WriteLine("TOTAL "+count+" video URL, Unicode, frame, geometry and input-shield checks passed");
    }
}
