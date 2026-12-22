using GLFW;
using static OpenGL.GL;


/*
    - Collatz Conjecture
*/


namespace my
{
    using thisClass = my.myObj_1630;

    public class myObj_1630 : myObject
    {
        // Priority
        public static int Priority => 10;
		public static System.Type Type => typeof(thisClass);

        private float x, y, dx, dy;
        private float size, A, R, G, B, angle = 0;

        private static int N = 0, shape = 0;
        private static bool doFillShapes = false;
        private static float dimAlpha = 0.05f;

        private static myScreenGradient grad = null;

        // ---------------------------------------------------------------------------------------------------------------

        public myObj_1630()
        {
            if (id != uint.MaxValue)
                generateNew();
        }

        // ---------------------------------------------------------------------------------------------------------------

        // One-time global initialization
        protected override void initGlobal()
        {
            colorPicker = new myColorPicker(gl_Width, gl_Height);
            list = new List<myObject>();

            // Global unmutable constants
            {
                N = 1;
                shape = rand.Next(5);
            }

            initLocal();
        }

        // ---------------------------------------------------------------------------------------------------------------

        // One-time local initialization
        private void initLocal()
        {
            doClearBuffer = myUtils.randomChance(rand, 1, 2);
            doClearBuffer = true;

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override string CollectCurrentInfo(ref int width, ref int height)
        {
            height = 600;

            string str = $"Obj = {Type}\n\n"                  +
                            myUtils.strCountOf(list.Count, N) +
                            $"file: {colorPicker.GetFileName()}"
                ;
            return str;
        }

        // ---------------------------------------------------------------------------------------------------------------

        // 
        protected override void setNextMode()
        {
            initLocal();
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void generateNew()
        {
            x = rand.Next(gl_Width);
            y = rand.Next(gl_Height);

            dx = myUtils.randFloat(rand);
            dy = myUtils.randFloat(rand);

            size = rand.Next(11) + 3;

            A = 1;
            R = (float)rand.NextDouble();
            G = (float)rand.NextDouble();
            B = (float)rand.NextDouble();

            colorPicker.getColor(x, y, ref R, ref G, ref B);

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Move()
        {
        }

        // ---------------------------------------------------------------------------------------------------------------

        static Dictionary<(int, int), int> _stats = new Dictionary<(int, int), int>();

        protected override void Show()
        {
            int n = rand.Next(250 * 1000 * 4 * 100) + 1;

            var seq = getCollatzSequence(n);

            const float angleConverter = (float)(Math.PI / 180);
            const float smallAngle = angleConverter * 7.0f;
            float angle = angleConverter * 90;
            float x = 10;
            float y = gl_Height - 10;

            //if (myUtils.randomChance(rand, 1, 111)) x += myUtils.randFloatSigned(rand) * 10.0f;

            int mode = 1;

            switch (mode)
            {
                case 0:
                    {
                        for (int i = 1; i < seq.Count; i++)
                        {
                            int value = seq[seq.Count - i - 1];

                            int len = (int)Math.Log10((double)value * 100) * 10;

                            //int len = (int)Math.Log2((double)value * 100000.0) * 1;

                            //len = (int)Math.Log2((double)value * 1.0) * 1;

                            //len = (int)(1.0 / Math.Log10((double)value * 1.0)) * 10;
                            //len = (int)Math.Log(i * 100) * 1;

                            angle -= (value % 2 == 0)
                                ? (float)(-smallAngle * 1.1f)
                                : (float)(+smallAngle * 2.0f);

                            float x1 = x + (float)Math.Sin(angle) * len;
                            float y1 = y + (float)Math.Cos(angle) * len;

                            myPrimitive._LineInst.setInstanceCoords(x, y, x1, y1);
                            myPrimitive._LineInst.setInstanceColor(1, 1, 1, 0.1f);

                            x = x1;
                            y = y1;
                        }
                    }
                    break;

                case 1:
                    {
                        float len = 100;

                        float r = 0.1f;
                        float g = 0.2f;
                        float b = 0.3f;

                        //r = myUtils.randFloat(rand);
                        //g = myUtils.randFloat(rand);
                        //b = myUtils.randFloat(rand);

                        int prev = -1;

                        for (int i = 1; i < seq.Count; i++)
                        {
                            int value = seq[seq.Count - i - 1];

                            if (_stats.ContainsKey((prev, value)))
                                _stats[(prev, value)]++;
                            else
                                _stats[(prev, value)] = 1;

                            len *= 0.9f;

                            if (len < 10)
                                len = 9;

/*
                            r += 0.025f;
                            g += 0.050f;
                            b += 0.025f;
*/
                            angle -= (value % 2 == 0)
                                ? (float)(-smallAngle * 1.1f)
                                : (float)(+smallAngle * 2.0f);

                            float x1 = x + (float)Math.Sin(angle) * len;
                            float y1 = y + (float)Math.Cos(angle) * len * 0.7f;

                            float add = 0;
                            add = _stats[(prev, value)] * 0.001f;

                            myPrimitive._Line.SetColor(r + add * 0.1f, g, b, 0.1f);
                            myPrimitive._Line.SetColorA(0.1f);
                            myPrimitive._Line.Draw(x, y, x1, y1, 1.0f + add/5);

                            myPrimitive._LineInst.setInstanceCoords(x, y, x1, y1);
                            myPrimitive._LineInst.setInstanceColor(r, g, b, 0.1f);

                            x = x1;
                            y = y1;

                            prev = value;
                        }
                    }
                    break;

                case 2:
                    {
                        y = gl_Height - 800;

                        float len = 100;

                        float r = 0.1f;
                        float g = 0.1f;
                        float b = 0.1f;

                        r = myUtils.randFloat(rand);
                        g = myUtils.randFloat(rand);
                        b = myUtils.randFloat(rand);

                        for (int i = 1; i < seq.Count; i++)
                        {
                            int value = seq[seq.Count - i - 1];

                            len *= len > 15 ? 0.98f : 0.99f;

                            if (len < 11)
                                len = 10;

                            // We can change multipier to get slightly different graphs
                            angle -= (value % 2 == 0)
                                ? (float)(-smallAngle * value * 0.001)
                                : (float)(+smallAngle * value * 0.001);

                            float x1 = x + (float)Math.Sin(angle) * len;
                            float y1 = y + (float)Math.Cos(angle) * len;

                            myPrimitive._LineInst.setInstanceCoords(x, y, x1, y1);
                            myPrimitive._LineInst.setInstanceColor(r, g, b, 0.1f);

                            x = x1;
                            y = y1;
                        }
                    }
                    break;
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Process(Window window)
        {
            uint cnt = 0;
            initShapes();

            clearScreenSetup(doClearBuffer, 0.1f);

            while (list.Count < N)
                list.Add(new thisClass());

            stopwatch = new StarfieldPlus.OpenGL.myUtils.myStopwatch(true);

            while (!Glfw.WindowShouldClose(window))
            {
                int Count = list.Count;

                processInput(window);

                // Swap fore/back framebuffers, and poll for operating system events.
                Glfw.SwapBuffers(window);
                Glfw.PollEvents();

                glDrawBuffer(GL_FRONT_AND_BACK);

                // Dim screen
                {
/*
                    if (doClearBuffer)
                    {
                        glClear(GL_COLOR_BUFFER_BIT);
                        grad.Draw();
                    }
                    else
                    {
                        dimScreen(dimAlpha);
                    }
*/
                }

                // Render Frame
                {
                    inst.ResetBuffer();
                    myPrimitive._LineInst.ResetBuffer();

                    for (int i = 0; i != Count; i++)
                    {
                        var obj = list[i] as thisClass;

                        obj.Show();
                        obj.Move();
                    }

                    myPrimitive._LineInst.Draw();

                    // Tell the fragment shader to do nothing with the existing instance opacity:
                    inst.SetColorA(0);
                    inst.Draw(false);
                }

                stopwatch.WaitAndRestart();
                cnt++;
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void initShapes()
        {
            myPrimitive.init_ScrDimmer();
            base.initShapes(shape, N, 0);

            myPrimitive.init_Line();

            myPrimitive.init_LineInst(10000);
            myPrimitive._LineInst.setAntialized(true);

            grad = new myScreenGradient();
            grad.SetRandomColors(rand, 0.2f);

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        private List<int> getCollatzSequence(int n)
        {
            List<int> sequence = new List<int>();

            long nLong = n;

            try
            {
                while (nLong != 1)
                {
                    sequence.Add((int)nLong);
                    if (nLong % 2 == 0)
                    {
                        nLong /= 2;
                    }
                    else
                    {
                        nLong = 3 * nLong + 1;
                    }
                }

                sequence.Add(1);
            }
            catch (System.Exception ex)
            {
                Console.WriteLine($"Error generating Collatz sequence: {ex.Message}");
            }

            return sequence;
        }

        // ---------------------------------------------------------------------------------------------------------------
    }
};
