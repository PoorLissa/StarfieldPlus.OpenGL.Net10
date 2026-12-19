using GLFW;
using static OpenGL.GL;
using System;
using System.Collections.Generic;


/*
    - Parent particles spawn spirals
*/


namespace my
{
    using thisClass = my.myObj_1600;

    public class myObj_1600 : myObject
    {
        // Priority
        public static int Priority => 10;
		public static System.Type Type => typeof(thisClass);

        private int frequency = 1, cntToLive = 0;
        private float x, y, dx, dy;
        private float size, A, R, G, B, angle = 0, dAngle = 0, dSize = 0;

        private static int N = 0, n = 0, shape = 0, mode = 0, childAngleMode = 0;
        private static bool doFillShapes = false, isDSize = false;
        private static float dimAlpha = 0.05f, maxSpd = 1.0f;

        private static myScreenGradient grad = null;

        private static List<thisClass> _deadParticles = new List<thisClass>();

        // ---------------------------------------------------------------------------------------------------------------

        public myObj_1600()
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
                N = rand.Next(10) + 100000;
                n = rand.Next(13) + 3;

                mode = rand.Next(3);
                childAngleMode = rand.Next(2);
                shape = rand.Next(5);

                frequency = rand.Next(3) + 1;
                isDSize = myUtils.randomChance(rand, 1, 3);
                maxSpd = 1.0f + myUtils.randFloat(rand) * rand.Next(5);

                if (myUtils.randomChance(rand, 1, 13))
                {
                    n += rand.Next(50);
                    maxSpd += rand.Next(7);
                }
            }

            initLocal();
        }

        // ---------------------------------------------------------------------------------------------------------------

        // One-time local initialization
        private void initLocal()
        {
            doClearBuffer = myUtils.randomChance(rand, 10, 11);

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override string CollectCurrentInfo(ref int width, ref int height)
        {
            height = 600;

            string str = $"Obj = {Type}\n\n"                             +
                            myUtils.strCountOf(list.Count, N)            +
                            $"n : {n}\n"                                 +
                            $"mode : {mode}\n"                           +
                            $"childAngleMode : {childAngleMode}\n"       +
                            $"maxSpd : {myUtils.fStr(maxSpd)}\n"         +
                            $"isDSize: {isDSize}\n"                      +
                            $"dead list count: {_deadParticles.Count}\n" +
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
            if (id < n)
            {
                switch (mode)
                {
                    case 0:
                        x = gl_x0;
                        y = gl_y0;

                        dx = maxSpd * myUtils.randFloatSigned(rand);
                        dy = maxSpd * myUtils.randFloatSigned(rand);
                        break;

                    case 1:
                        x = rand.Next(gl_Width);
                        y = rand.Next(gl_Height);
                        dx = dy = 0;
                        break;

                    case 2:
                        {
                            if (rand.Next(2) == 0)
                            {
                                goto case 0;
                            }
                            else
                            {
                                goto case 1;
                            }
                        }
                }

                size = 3;
                angle = 0;
                dAngle = 0.1f * myUtils.randomSign(rand);
                dAngle = (0.025f + myUtils.randFloat(rand) * 0.2f) * myUtils.randomSign(rand);
                dSize = 0.01f + myUtils.randFloat(rand) * 0.1f;

                cntToLive = 1000 + rand.Next(3333);

                A = 1;

                do {
                    R = (float)rand.NextDouble();
                    G = (float)rand.NextDouble();
                    B = (float)rand.NextDouble();
                }
                while (R + G + B < 0.75f);
            }
            else
            {
                ;
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Move()
        {
            x += dx;
            y += dy;

            if (id < n)
            {
                switch (mode)
                {
                    case 2:
                        {
                            if (myUtils.randomChance(rand, 1, 11))
                                dx = maxSpd * myUtils.randFloatSigned(rand);

                            if (myUtils.randomChance(rand, 1, 11))
                                dy = maxSpd * myUtils.randFloatSigned(rand);
                        }
                        break;
                }

                for (int i = 0; i < frequency; i++)
                {
                    if (_deadParticles.Count > 0)
                    {
                        int last = _deadParticles.Count - 1;

                        var obj = _deadParticles[last];
                        _deadParticles.RemoveAt(last);

                        {
                            var parent = this;
                            float currentAngle = parent.angle;
                            parent.angle += parent.dAngle;

                            obj.size = 1;
                            obj.x = parent.x;
                            obj.y = parent.y;

                            switch (childAngleMode)
                            {
                                case 0:
                                    break;

                                case 1:
                                    currentAngle = (float)Math.Sin(currentAngle);
                                    break;
                            }

                            obj.dx = (float)(1.0 * Math.Sin(currentAngle));
                            obj.dy = (float)(1.0 * Math.Cos(currentAngle));
                            obj.dSize = parent.dSize;

                            obj.A = 0.9f;

                            obj.R = parent.R;
                            obj.G = parent.G;
                            obj.B = parent.B;
                        }

                        list.Add(obj);
                    }
                }

                switch (mode)
                {
                    case 0:
                        {
                            int offset = 100;

                            if (x < offset)
                                dx += 0.01f;

                            if (y < offset)
                                dy += 0.01f;

                            if (x > gl_Width - offset)
                                dx -= 0.01f;

                            if (y > gl_Height - offset)
                                dy -= 0.01f;
                        }
                        break;

                    case 1:
                        {
                            if (--cntToLive == 0)
                                generateNew();
                        }
                        break;
                }
            }
            else
            {
                A -= 0.001f;

                if (isDSize)
                {
                    size += dSize;
                    A -= 0.001f;
                }

                if (A <= 0 || x < -500 || x > gl_Width + 500 || y < -500 || y > gl_Height + 500)
                {
                    list.Remove(this);
                    _deadParticles.Add(this);
                }
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Show()
        {
            float size2x = size * 2;

            switch (shape)
            {
                // Instanced squares
                case 0:
                    myPrimitive._RectangleInst.setInstanceCoords(x - size, y - size, size2x, size2x);
                    myPrimitive._RectangleInst.setInstanceColor(R, G, B, A);
                    myPrimitive._RectangleInst.setInstanceAngle(angle);
                    break;

                // Instanced triangles
                case 1:
                    myPrimitive._TriangleInst.setInstanceCoords(x, y, size2x, angle);
                    myPrimitive._TriangleInst.setInstanceColor(R, G, B, A);
                    break;

                // Instanced circles
                case 2:
                    myPrimitive._EllipseInst.setInstanceCoords(x, y, size2x, angle);
                    myPrimitive._EllipseInst.setInstanceColor(R, G, B, A);
                    break;

                // Instanced pentagons
                case 3:
                    myPrimitive._PentagonInst.setInstanceCoords(x, y, size2x, angle);
                    myPrimitive._PentagonInst.setInstanceColor(R, G, B, A);
                    break;

                // Instanced hexagons
                case 4:
                    myPrimitive._HexagonInst.setInstanceCoords(x, y, size2x, angle);
                    myPrimitive._HexagonInst.setInstanceColor(R, G, B, A);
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

            stopwatch = new StarfieldPlus.OpenGL.myUtils.myStopwatch(true);

            while (list.Count < n)
            {
                list.Add(new thisClass());
            }

            while (_deadParticles.Count < (N - n))
            {
                _deadParticles.Add(new thisClass());
            }

            while (!Glfw.WindowShouldClose(window))
            {
                int Count = list.Count;

                processInput(window);

                // Swap fore/back framebuffers, and poll for operating system events.
                Glfw.SwapBuffers(window);
                Glfw.PollEvents();

                // Dim screen
                {
                    if (doClearBuffer)
                    {
                        glClear(GL_COLOR_BUFFER_BIT);
                        grad.Draw();
                    }
                    else
                    {
                        dimScreen(dimAlpha);
                    }
                }

                // Render Frame
                {
                    inst.ResetBuffer();

                    for (int i = 0; i != Count; i++)
                    {
                        var obj = list[i] as thisClass;
                        obj.Show();
                    }

                    for (int i = 0; i != list.Count; i++)
                    {
                        var obj = list[i] as thisClass;
                        obj.Move();
                    }

                    if (doFillShapes)
                    {
                        // Tell the fragment shader to multiply existing instance opacity by 0.5:
                        inst.SetColorA(-0.5f);
                        inst.Draw(true);
                    }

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

            grad = new myScreenGradient();
            grad.SetRandomColors(rand, 0.2f);

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------
    }
};
