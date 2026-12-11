using KenshiCore.Mods;
using KenshiCore.Utilities;
using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace KenshiPatcher
{
    public static class PatcherCommands
    {
        public static CommandManager<PatcherService> Create()
        {
            var cm = new CommandManager<PatcherService>(() => new PatcherService());


            void ModCommand(string name, string description, Func<PatcherService, List<ModItem>, Task<int>> run)  => 
                cm.Register(name, $"<mod1.mod,mod2.mod> {description}",
                    (svc, cmdArgs) => run(svc, svc.GetSelectedMods(string.Join(" ", cmdArgs))));

            cm.Register("--updateall", "updates all active patches",
                (svc, _) => svc.Patch(ModRepository.Instance.GetMergedMods().Values.ToList(), isUpdate: true));

            ModCommand("--update", "updates the selected patches", (svc, mods) => svc.Patch(mods, isUpdate: true));
            ModCommand("--freshpatch", "fresh patches the selected patches", (svc, mods) => svc.Patch(mods, isUpdate: false));
            ModCommand("--reset", "resets the selected patches", (svc, mods) =>
            {
                svc.ResetPatch(mods);
                return Task.FromResult(0);
            });

            /*cm.Register("--listpatches", "lists installed mods that are patches", _ =>
            {
                Console.WriteLine("The following mods are patches:");
                foreach (var p in PatcherService.GetPatchMods())
                    Console.WriteLine(p);
                return Task.FromResult(0);
            });*/

            cm.Register("--listpatchpaths", "lists the full paths of installed patches", _ =>
            {
                Tables.Print(Tables.Select(PatcherService.GetPatchInfo(), "Path"), header: false);
                return Task.FromResult(0);
            });
            cm.Register("--listpatchinfo", "lists installed patches with state, selected status and source", _ =>
            {
                Tables.Print(Tables.Select(PatcherService.GetPatchInfo(), "Name", "State", "Active", "Source"));
                return Task.FromResult(0);
            });






            return cm;
        }
    }
}
