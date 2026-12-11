using KenshiCore;
using KenshiCore.Mods;
using KenshiCore.OgreEngineering;
using KenshiCore.UI;
using KenshiCore.Utilities;
using KenshiPatcher.Forms;
using System.Globalization;
using System.Runtime.InteropServices;
using static KenshiCore.OgreEngineering.SkeletonEngineer;

namespace KenshiPatcher;

//MeshEngineer me = new MeshEngineer();
//string path = "c:/steamgames/steamapps/workshop/content/233860/1745686349/items/armour/meshes/T-8armour_Male_New.mesh";
//Bones 17, 3, 8, 25, 15, 27, 12, 13 influences vertices in mesh T-8armour_Male_New.mesh
//Influenced by Bone 0: False


//string path = "C:/SteamGames/steamapps/workshop/content/233860/3431094535/items/armour/meshes/KNIVES_Male.mesh";

//c:\steamgames\steamapps\workshop\content\233860\1745686349\items\armour\meshes\T-8armour_Male_New.mesh
//me.LoadMeshFile(path);

//CoreUtils.Print($"Influenced by Bone 28: {me.IsInfluencedByBone(28)}");
//CoreUtils.Print($"get influence is: {me.GetBoneInfluence(28)}");
//CoreUtils.Print($"get influence is: {me.GetBoneInfluence(18)}");
//CoreUtils.Print($"Influence info is: {me.GetBoneInfluenceInfo()}");
//CoreUtils.Print(me.getSkeletonLink());//0.15
//CoreUtils.Print($"Intersection Ratio: {me.IntersectionRatio(new float[] { -0.736383f, -0.349374f, 9.11016f }, new float[] { 0.736383f, -1.81043f, 7.50407f })}");
//CoreUtils.Print($"Does Intersects: {me.Intersects(new float[] { -0.991338f, -1.25691f, 16.8542f }, new float[] { 0.991338f, 1.62372f, 16.1415f }, false)}");
//CoreUtils.Print($"Does Intersects: {me.Intersects(new float[] { -0.991338f, -1.25691f, 16.8542f }, new float[] { 0.991338f, 1.62372f, 16.1415f }, false)}");
static class Program
{
    [DllImport("kernel32.dll")] static extern bool AttachConsole(int dwProcessId);
    [DllImport("kernel32.dll")] static extern bool AllocConsole();
    const int ATTACH_PARENT_PROCESS = -1;
    static async Task<int> RunCli(string[] args)
    {
        bool attached = AttachConsole(ATTACH_PARENT_PROCESS);
        if (!attached) AllocConsole();

        Console.SetOut(new StreamWriter(Console.OpenStandardOutput()) { AutoFlush = true });
        Console.SetError(new StreamWriter(Console.OpenStandardError()) { AutoFlush = true });

        //UiService.Headless = true;
        ProgressController.Instance.Build();
        int code = 1;

        try
        {
            code = await PatcherCommands.Create().RunCommands(args);
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine(ex);
        }
        finally
        {
            if (!attached)
            {
                Console.WriteLine($"Exit code {code}.\n Press any key to close...");
                Console.ReadKey();
            }
        }
        return code;
    }

    [STAThread]
    static int Main(string[] args)
    {
        Logger.Mute("MeshChunk.cs");

        AppDomain.CurrentDomain.UnhandledException += (s, e) =>File.WriteAllText(Path.Combine(AppContext.BaseDirectory, "crash.log"), e.ExceptionObject.ToString());
        CoreUtils.SetToggle("update_delta", false);
        CoreUtils.SetToggle("headless", args.Length > 0);
        if (CoreUtils.GetToggle("headless"))
            return RunCli(args).GetAwaiter().GetResult(); 
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
        return 0;
    }
}