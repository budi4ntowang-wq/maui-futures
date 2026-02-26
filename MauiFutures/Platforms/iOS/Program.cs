using ObjCRuntime;
using UIKit;

namespace MauiFutures.Platforms.iOS;

public class Program
{
    static void Main(string[] args)
    {
        UIApplication.Main(args, null, typeof(AppDelegate));
    }
}
