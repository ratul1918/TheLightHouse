"""Stage Editor-only normal-input tests into a disposable copy, never the working project."""
import pathlib
import subprocess
import sys

here = pathlib.Path(__file__).resolve().parent
root = here.parents[2]
project = pathlib.Path(sys.argv[1]).resolve()
scripts = project/'Assets/_Project/Scripts'
if project == root or project.is_relative_to(root) or not (project/'ConnectedTestCopy').exists():
    raise ValueError("Use a disposable project marked ConnectedTestCopy")
subprocess.run([sys.executable, str(root/'tools/minigame-showcase/qa/standalone/stage_campaign.py'),str(project)],check=True)
core = scripts/'Core'
editor = scripts/'Editor'
(scripts/'QA.cs').write_text('[assembly:System.Runtime.CompilerServices.InternalsVisibleTo("Assembly-CSharp-Editor")]\n')
driver = core/'NativeCampaignQa.cs'
s = driver.read_text()
driver.unlink()
s = s[:s.index('        [RuntimeInitializeOnLoadMethod')] + '''        public static async Awaitable Play(Keyboard keys)
        {
            await Awaitable.NextFrameAsync();
''' + s[s.index('            Application.SetStackTraceLogType'):]
s = s.replace('keyboard = InputSystem.AddDevice<Keyboard>();','keyboard = keys;').replace('InputSystem.RemoveDevice(keyboard);','')
s = s.replace('if (!KeeperProfile.Ready) await MenuClick("PLAY OFFLINE");','if(Environment.GetEnvironmentVariable("WATCH_OFFLINE")=="1"){if(!KeeperProfile.Ready)await MenuClick("PLAY OFFLINE");}else Require(CoastClient.Current.Live && KeeperProfile.Ready, "authenticated campaign");')
s = s.replace('fresh offline profile','fresh account').replace('Application.Quit(exit);','if(exit!=0)throw new InvalidOperationException("Connected campaign failed");')
s = s.replace('CampaignFrames(() => collect);','').replace('bool collect = true;', '').replace('collect = false;', '')
s = s.replace('InputSystem.QueueStateEvent(keyboard, new KeyboardState(key));','InputState.Change(keyboard,new KeyboardState(key),InputUpdateType.Dynamic);')
s = s.replace('InputSystem.QueueStateEvent(keyboard, new KeyboardState());','InputState.Change(keyboard,new KeyboardState(),InputUpdateType.Dynamic);')
s = s.replace('InputState.Change(keyboard,new KeyboardState(key),InputUpdateType.Dynamic);','''void Press(){
                if (InputState.currentUpdateType!=InputUpdateType.Dynamic) return;
                InputSystem.onAfterUpdate-=Press;
                InputState.Change(keyboard,new KeyboardState(key),InputUpdateType.Dynamic);
            }
            InputSystem.onAfterUpdate+=Press;
            await Awaitable.NextFrameAsync();''')
s = s.replace('await Tap(Key.Space, .06f);','''{
                    await Tap(Key.Space, .10f);
                    if(!Beats.Contains("A2-B04") && Time.realtimeSinceStartup>deadline-18){
                        Keys(Key.LeftShift, Key.A);
                        await Awaitable.WaitForSecondsAsync(.19f);
                        Keys(Key.LeftShift, Key.D);
                        await Awaitable.WaitForSecondsAsync(.19f);
                        Keys();
                    }
                }''')
s = s.replace('            Debug.Log($"PHASE7 USED','''            if(target is Door d)Debug.Log($"DOOR {d.DoorId} open={d.IsOpen} blocker={d.Obstruction}");
            Debug.Log($"PHASE7 USED''')
s = s.replace('await ActFive();\n            }\n            catch (Exception failure)', '''await ActFive();
                await Awaitable.WaitForSecondsAsync(5);
                var required = new[]{6,7,9,6,6}.SelectMany((count,act) => Enumerable.Range(1,count)
                    .Where(b=>act!=2 || b<5 || b==9).Select(b=>$"A{act+1}-B0{b}"));
                Require(required.All(Beats.Contains),"complete required campaign route");
                Debug.Log($"UNIQUE BEATS {Beats.Distinct().Count()} of 34 including optional storm events");
            }
            catch (Exception failure)''')
s=s.replace('if (!Committed("A4-B03"))','''if(Environment.GetEnvironmentVariable("WATCH_BOARD")=="1"){
                await Tap(Key.J);
                await Awaitable.WaitForSecondsAsync(.35f);
                foreach(string name in new[]{"Evidence board","Marguerite page","Keeper’s warning"}){
                    var choice=Object.FindObjectsByType<Button>().FirstOrDefault(b=>b.name==name);
                    if(!choice){Debug.LogWarning("WATCH missing button "+name);break;}
                    await Click(choice);
                    await Awaitable.WaitForSecondsAsync(.35f);
                }
                Debug.Log("WATCH LINK "+WatchLog.Current.Has("watch/link/0"));
                await Awaitable.WaitForSecondsAsync(2);
                if(Object.FindAnyObjectByType<JournalUI>().IsOpen)await Tap(Key.J);
            }
            if (!Committed("A4-B03"))''')
s=s.replace('await Interact(Object.FindAnyObjectByType<Ledger>());','''await Until(()=>!MiniGameScreen.IsOpen && !Player.InteractionBlocked && Player.FpvHands is not { IsTransitioning:true }, "recorder releases both hands",15);
                var ledger=Object.FindAnyObjectByType<Ledger>();
                for(int attempt=0;attempt<4 && !reader.IsOpen && !Committed("A4-B04");attempt++){
                    await Awaitable.WaitForSecondsAsync(.55f);
                    if(reader.IsOpen || Committed("A4-B04"))break;
                    await Interact(ledger);
                    await Awaitable.WaitForSecondsAsync(1.2f);
                }''')
(editor/'NativeCampaignQa.cs').write_text(s)
source=core/'StandaloneMiniGameInputQa.cs'
s=source.read_text()
source.unlink()
s=s[:s.index('        [RuntimeInitializeOnLoadMethod')]+s[s.index('        internal async Awaitable Solve'):]
# Mouse-clicking an installed elbow rotates it in the production board.
s=s.replace('await Tap(Key.R); // West and north.', 'await Point(FuelCell(6));')
s=s.replace('await Tap(Key.R); await Tap(Key.R); await Tap(Key.R); // South and east.', 'for(int i=0;i<3;i++) await Point(FuelCell(11));')
s=s.replace('case DeviceKind.Dynamo: await Power(); break;', '''case DeviceKind.Dynamo:
                    if(!CoastClient.Current.Racing){await Power();break;}
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState(Key.E));
                    await Wait(()=>!CoastClient.Current.Racing,"timed charge",45);
                    InputSystem.QueueStateEvent(keyboard,new KeyboardState());
                    break;''')
for state in ['key','','Key.E']:
    s = s.replace(f'InputSystem.QueueStateEvent(keyboard,new KeyboardState({state}));',
                  f'InputState.Change(keyboard,new KeyboardState({state}),InputUpdateType.Dynamic);')
s=s[:s.index('        static async void Film')] + '''        static async Awaitable Capture(string name) => await Awaitable.NextFrameAsync();
    }
}
'''
(editor/'StandaloneMiniGameInputQa.cs').write_text(s)
(editor/'SubjectivePlayMode.Body.cs').write_text((here/'ConnectedInput.cs').read_text())
