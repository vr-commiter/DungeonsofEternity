using System.Threading;
using TrueGearSDK;
using System.Linq;


namespace MyTrueGear
{
    public class TrueGearMod
    {
        private static int pullAttackCount = 0;
        private static TrueGearPlayer _player = null;

        private static ManualResetEvent teleporterpadMRE = new ManualResetEvent(false);
        private static ManualResetEvent bowpullMRE = new ManualResetEvent(false);
        private static ManualResetEvent lefthandstaffbeamMRE = new ManualResetEvent(false);
        private static ManualResetEvent righthandstaffbeamMRE = new ManualResetEvent(false);
        private static ManualResetEvent heartbeatMRE = new ManualResetEvent(false);
        private static ManualResetEvent pullattackMRE = new ManualResetEvent(false);


        public void TeleporterPad()
        {
            while(true)
            {
                teleporterpadMRE.WaitOne();
                _player.SendPlay("TeleporterPad");
                Thread.Sleep(100);
            }            
        }

        public void BowPull()
        {
            while (true)
            {
                bowpullMRE.WaitOne();
                _player.SendPlay("BowPull");
                Thread.Sleep(100);
            }
        }

        public void LeftHandStaffBeam()
        {
            while (true)
            {
                lefthandstaffbeamMRE.WaitOne();
                _player.SendPlay("LeftHandStaffBeam");
                Thread.Sleep(150);
            }
        }

        public void RightHandStaffBeam()
        {
            while (true)
            {
                righthandstaffbeamMRE.WaitOne();
                _player.SendPlay("RightHandStaffBeam");
                Thread.Sleep(150);
            }
        }

        public void HeartBeat()
        {
            while (true)
            {
                heartbeatMRE.WaitOne();
                _player.SendPlay("HeartBeat");
                Thread.Sleep(400);
            }
        }

        public void PullAttack()
        {
            while (true)
            {
                pullattackMRE.WaitOne();
                pullAttackCount++;
                if (pullAttackCount > 3)
                {
                    _player.SendPlay("PullAttack");
                }                
                Thread.Sleep(100);
            }
        }

        public TrueGearMod() 
        {
            _player = new TrueGearPlayer("3189340","Dungeons of Eternity");
            _player.PreSeekEffect("DefaultDamage");
            _player.Start();
            new Thread(new ThreadStart(this.TeleporterPad)).Start();
            new Thread(new ThreadStart(this.BowPull)).Start();
            new Thread(new ThreadStart(this.LeftHandStaffBeam)).Start();
            new Thread(new ThreadStart(this.RightHandStaffBeam)).Start();
            new Thread(new ThreadStart(this.HeartBeat)).Start();
            new Thread(new ThreadStart(this.PullAttack)).Start();
        }    


        public void Play(string Event)
        { 
            _player.SendPlay(Event);
        }

        
        public void PlayAngle(string tmpEvent, float tmpAngle, float tmpVertical)
        {
            try
            {
                float angle = (tmpAngle - 22.5f) > 0f ? tmpAngle - 22.5f : 360f - tmpAngle;
                int horCount = (int)(angle / 45) + 1;

                int verCount = tmpVertical > 0.1f ? -4 : tmpVertical < -0.5f ? 8 : 0;


                EffectObject oriObject = _player.FindEffectByUuid(tmpEvent);

                TrueGearSDK.SimpleJSON.JSONObject jsonObject = (TrueGearSDK.SimpleJSON.JSONObject)oriObject.ToJsonObject().Clone();

                EffectObject rootObject = EffectObject.ToObject(jsonObject);


                foreach (TrackObject track in rootObject.trackList)
                {
                    if (track.action_type == ActionType.Shake)
                    {
                        for (int i = 0; i < track.index.Length; i++)
                        {
                            if (verCount != 0)
                            {
                                track.index[i] += verCount;
                            }
                            if (horCount < 8)
                            {
                                if (track.index[i] < 50)
                                {
                                    int remainder = track.index[i] % 4;
                                    if (horCount <= remainder)
                                    {
                                        track.index[i] = track.index[i] - horCount;
                                    }
                                    else if (horCount <= (remainder + 4))
                                    {
                                        var num1 = horCount - remainder;
                                        track.index[i] = track.index[i] - remainder + 99 + num1;
                                    }
                                    else
                                    {
                                        track.index[i] = track.index[i] + 2;
                                    }
                                }
                                else
                                {
                                    int remainder = 3 - (track.index[i] % 4);
                                    if (horCount <= remainder)
                                    {
                                        track.index[i] = track.index[i] + horCount;
                                    }
                                    else if (horCount <= (remainder + 4))
                                    {
                                        var num1 = horCount - remainder;
                                        track.index[i] = track.index[i] + remainder - 99 - num1;
                                    }
                                    else
                                    {
                                        track.index[i] = track.index[i] - 2;
                                    }
                                }
                            }
                        }
                        if (track.index != null)
                        {
                            track.index = track.index.Where(i => !(i < 0 || (i > 19 && i < 100) || i > 119)).ToArray();
                        }
                    }
                    else if (track.action_type == ActionType.Electrical)
                    {
                        for (int i = 0; i < track.index.Length; i++)
                        {
                            if (horCount <= 4)
                            {
                                track.index[i] = 0;
                            }
                            else
                            {
                                track.index[i] = 100;
                            }
                            if (horCount == 1 || horCount == 8 || horCount == 4 || horCount == 5)
                            {
                                track.index = new int[2] { 0, 100 };
                            }

                        }
                    }
                }
                _player.SendPlayEffectByContent(rootObject);
            }
            catch (System.Exception ex)
            {
                _player.SendPlay(tmpEvent);
            }
        }



        public void StartTeleporterPad()
        {
            teleporterpadMRE.Set();
        }

        public void StopTeleporterPad()
        {
            teleporterpadMRE.Reset();
        }

        public void StartBowPull()
        {
            bowpullMRE.Set();
        }

        public void StopBowPull()
        {
            bowpullMRE.Reset();
        }

        public void StartLeftHandStaffBeam()
        {
            lefthandstaffbeamMRE.Set();
        }

        public void StopLeftHandStaffBeam()
        {
            lefthandstaffbeamMRE.Reset();
        }

        public void StartRightHandStaffBeam()
        {
            righthandstaffbeamMRE.Set();
        }

        public void StopRightHandStaffBeam()
        {
            righthandstaffbeamMRE.Reset();
        }

        public void StartHeartBeat()
        {
            heartbeatMRE.Set();
        }

        public void StopHeartBeat()
        {
            heartbeatMRE.Reset();
        }

        public void StartPullAttack()
        {
            pullattackMRE.Set();
            pullAttackCount = 0;
        }

        public void StopPullAttack()
        {
            pullattackMRE.Reset();
            pullAttackCount = 0;
        }

    }
}
