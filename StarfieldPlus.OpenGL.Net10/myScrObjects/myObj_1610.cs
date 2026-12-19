using GLFW;
using static OpenGL.GL;


/*
    - Warped gravity
*/


namespace my
{
    using thisClass = my.myObj_1610;

    public class myObj_1610 : myObject
    {
        // Priority
        public static int Priority => 910;
		public static System.Type Type => typeof(thisClass);

        const float TWO_PI = 6.28318530718f;

        private bool isAttract;
        private int ttl, ownGravMode, colorAbsorptionRate;
        private float x, y, dx, dy;
        private float size, A, R, G, B, angle = 0, dAngle, mass = 1, totalPull;
        private float weightedR, weightedG, weightedB;

        private static bool usePredefinedPts = false, useRandMass = false;
        private static int N = 0, n = 0, shape = 0, gravMode = 0, distribMode = -1, frameSkipper = 1, attractorColorMode = -1;
        private static int distrParam1 = -1, distrParam2 = -1, distrParam3 = -1, distrParam4 = -1;
        private static int globalColorStage = 0, globalColorTtl = 0;
        private static float gl_R = 0, gl_G = 0, gl_B = 0;
        private static float dimAlpha = 0.05f;

        private static myScreenGradient grad = null;

        // ---------------------------------------------------------------------------------------------------------------

        public myObj_1610()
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
                N = 500000;
                n = 3 + rand.Next(7);

                frameSkipper = 1;

                shape = rand.Next(5);
                shape = 0;
                gravMode = rand.Next(3);

                usePredefinedPts = myUtils.randomChance(rand, 1, 3);
                useRandMass = myUtils.randomChance(rand, 1, 3);

                if (usePredefinedPts)
                {
                    n = myUtils.randomChance(rand, 1, 2)
                            ? 5
                            : 7;
                }

                globalColorTtl = 10000;
            }

            initLocal();
        }

        // ---------------------------------------------------------------------------------------------------------------

        // One-time local initialization
        private void initLocal()
        {
            doClearBuffer = myUtils.randomChance(rand, 99, 100);

            if (list.Count > 0)
            {
                grad.SetRandomColors(rand, 0.2f);

                frameSkipper = 1;
                gravMode = rand.Next(3);
                usePredefinedPts = myUtils.randomChance(rand, 1, 3);
                useRandMass = myUtils.randomChance(rand, 1, 3);

                distribMode = -1;
                attractorColorMode = -1;
                distrParam1 = -1;
                distrParam2 = -1;
                distrParam3 = -1;
                distrParam4 = -1;

                globalColorStage = 0;
                globalColorTtl = 0;

                for (int i = 0; i < N; i++)
                {
                    var obj = list[i] as thisClass;
                    obj.generateNew();
                }
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override string CollectCurrentInfo(ref int width, ref int height)
        {
            height = 600;

            string str = $"Obj = {Type}\n\n"                               +
                            myUtils.strCountOf(list.Count, N)              +
                            $"n : {n}\n"                                   +
                            $"gravMode : {gravMode}\n"                     +
                            $"distribMode : {distribMode}\n"               +
                            $"attractorColorMode : {attractorColorMode}\n" +
                            $"usePredefinedPts : {usePredefinedPts}\n"     +
                            $"useRandMass : {useRandMass}\n"               +
                            $"frameSkipper : {frameSkipper}\n"             +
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
            dx = dy = 0;

            if (id < n)
            {
                if (usePredefinedPts)
                {
                    float[] arrX = { gl_x0 - 1000, gl_x0 - 500, gl_x0, gl_x0 + 500, gl_x0 + 1000,       gl_x0,       gl_x0,     8,     9,     0 };
                    float[] arrY = {        gl_y0,       gl_y0, gl_y0,       gl_y0,        gl_y0, gl_y0 - 500, gl_y0 + 500, gl_y0, gl_y0, gl_y0 };

                    x = arrX[id];
                    y = arrY[id];
                }
                else
                {
                    x = rand.Next(gl_Width);
                    y = rand.Next(gl_Height);
                }

                size = 3;
                mass = 1000 + (useRandMass ? rand.Next(3333) : 0);
                ttl = 10000 + rand.Next(12345);
                colorAbsorptionRate = 10;
                dAngle = myUtils.randFloatSigned(rand, 0.01f) * 0.1f;

                switch (rand.Next(3))
                {
                    case 0: colorAbsorptionRate += rand.Next(10); break;
                    case 1: colorAbsorptionRate += rand.Next(100); break;
                    case 2: colorAbsorptionRate += rand.Next(1000); break;
                }

                getHeavyParticleColor();

                isAttract = myUtils.randomChance(rand, 7, 8);

                switch (gravMode)
                {
                    case 0: ownGravMode = 0; break;
                    case 1: ownGravMode = 1; break;
                    case 2: ownGravMode = rand.Next(2); break;
                }
            }
            else
            {
                size = 0.5f;
                mass = 1.0f;

                //mass = 0.5f + myUtils.randFloat(rand) * rand.Next(11);

                colorPicker.getColor(x, y, ref R, ref G, ref B);
                A = 0.25f;
                A = 0.3f;
                ttl = 3;

                setInitialDistribution();
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Move()
        {
            //System.Diagnostics.Trace.WriteLine($"max dist = {max_dist}");

            x += dx;
            y += dy;
            angle += dAngle;

            //dx *= 0.99999f;
            //dy *= 0.99999f;

            if (id < n)
            {
                if (ttl % frameSkipper == 0)
                {
                    // Runs concurrently on multiple threads
                    System.Threading.Tasks.Parallel.For(n, list.Count, i =>
                    {
                        func1(i);
                        return;
                        switch (ownGravMode)
                        {
                            case 0: func1(i); break;
                            case 1: func2(i); break;
                        }
                    });
                }

                if (--ttl == 0)
                    generateNew();

                if (--globalColorTtl == 0)
                    setGlobalColor();
            }
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Show()
        {
            float size2x = size * 2;

            myPrimitive._RectangleInst.setInstanceCoords(x - size, y - size, size2x, size2x);
            myPrimitive._RectangleInst.setInstanceColor(R, G, B, A);
            myPrimitive._RectangleInst.setInstanceAngle(angle);
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Process(Window window)
        {
            initShapes();

            while (list.Count < N)
                list.Add(new thisClass());

            clearScreenSetup(doClearBuffer, 0.1f);

            while (!Glfw.WindowShouldClose(window))
            {
                int Count = list.Count;

                Glfw.SwapInterval(0);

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
                        obj.Move();
                    }

                    // Tell the fragment shader to do nothing with the existing instance opacity:
                    inst.SetColorA(0);
                    inst.Draw(false);
                }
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
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void func1(int i)
        {
            var obj = list[i] as thisClass;

            float Grav = 0.00001f;
            float dX = obj.x - x;
            float dY = obj.y - y;

            float dist2 = (dX * dX + dY * dY) + 1e-4f;
            float dist_inv = 1.0f / (float)Math.Sqrt(dist2);
            int sign = isAttract ? -1 : +1;
            float F = Grav * (obj.mass * mass) * dist_inv * sign;

            obj.dx += F * dX;
            obj.dy += F * dY;

            // set color
            {
                if (id == 0)
                {
                    obj.weightedR = obj.weightedG = obj.weightedB = obj.totalPull = 0;
                }

                float weight = F * sign;

                obj.weightedR += weight * R;
                obj.weightedG += weight * G;
                obj.weightedB += weight * B;
                obj.totalPull += weight;

                if (id == n - 1)
                {
                    if (obj.totalPull > 0)
                    {
                        float invTotalPull = 1.0f / obj.totalPull;

                        float targetR = obj.weightedR * invTotalPull;
                        float targetG = obj.weightedG * invTotalPull;
                        float targetB = obj.weightedB * invTotalPull;

                        float blend = colorAbsorptionRate * obj.totalPull;

                        if (blend < 0.0f) blend = 0.0f;
                        if (blend > 1.0f) blend = 1.0f;

                        obj.R += (targetR - obj.R) * blend;
                        obj.G += (targetG - obj.G) * blend;
                        obj.B += (targetB - obj.B) * blend;
                    }
                }
            }
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void func2(int i)
        {
            var obj = list[i] as thisClass;

            float Grav = 0.01f;
            float dX = obj.x - x;
            float dY = obj.y - y;

            float dist2 = (dX * dX + dY * dY) + 1e-4f;
            float dist2_inv = 1.0f / dist2;
            int sign = isAttract ? -1 : +1;
            float F = Grav * (obj.mass * mass) * dist2_inv * sign;

            obj.dx += F * dX;
            obj.dy += F * dY;

            // set color
            {
                if (id == 0)
                {
                    obj.weightedR = obj.weightedG = obj.weightedB = obj.totalPull = 0;
                }

                float weight = F * sign;

                obj.weightedR += weight * R;
                obj.weightedG += weight * G;
                obj.weightedB += weight * B;
                obj.totalPull += weight;

                if (id == n - 1)
                {
                    if (obj.totalPull > 0)
                    {
                        float invTotalPull = 1.0f / obj.totalPull;

                        float targetR = obj.weightedR * invTotalPull;
                        float targetG = obj.weightedG * invTotalPull;
                        float targetB = obj.weightedB * invTotalPull;

                        float blend = colorAbsorptionRate * obj.totalPull;

                        if (blend < 0.0f) blend = 0.0f;
                        if (blend > 1.0f) blend = 1.0f;

                        obj.R += (targetR - obj.R) * blend;
                        obj.G += (targetG - obj.G) * blend;
                        obj.B += (targetB - obj.B) * blend;
                    }
                }
            }
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void setInitialDistribution()
        {
            void softenCoords() {
                x += myUtils.randFloatSigned(rand);
                y += myUtils.randFloatSigned(rand);
            }

            if (distribMode < 0)
            {
                distribMode = rand.Next(7);
            }

            distribMode = 0;

            switch (distribMode)
            {
                // Random x, random y : full screen (or very large symmetrical box)
                case 0:
                    {
                        if (distrParam1 < 0)
                            distrParam1 = rand.Next(3);

                        if (distrParam2 < 0)
                            distrParam2 = rand.Next(100);

                        distrParam1 = 1;

                        if (distrParam1 == 0)
                        {
                            x = rand.Next(gl_Width);
                            y = rand.Next(gl_Height);
                        }
                        else if (distrParam1 == 1)
                        {
                            x = rand.Next(gl_Width);
                            y = rand.Next(gl_Width) - gl_Width / 4;
                        }
                        else
                        {
                            x = distrParam2 / 2 + rand.Next(gl_Width - distrParam2);
                            y = distrParam2 / 2 + rand.Next(gl_Height - distrParam2);
                        }
                    }
                    break;

                // Random x, random y : box
                case 1:
                    {
                        if (distrParam1 < 0)
                            distrParam1 = 300 + rand.Next(gl_x0);

                        if (distrParam2 < 0)
                            distrParam2 = 300 + rand.Next(gl_y0);

                        if (distrParam3 < 0)
                            distrParam3 = rand.Next(3 * gl_x0 / 2);

                        if (distrParam4 < 0)
                            distrParam4 = rand.Next(gl_y0);

                        x = rand.Next(distrParam1) + distrParam3;
                        y = rand.Next(distrParam2) + distrParam4;
                    }
                    break;

                // Random x, y fills the center stripe
                case 2:
                    {
                        if (distrParam1 < 0)
                            distrParam1 = 3 + rand.Next(666);

                        x = rand.Next(gl_Width);
                        y = gl_y0 - distrParam1 / 2 + rand.Next(distrParam1);
                    }
                    break;

                // Random x, y forms 2 horizontal lines
                case 3:
                    {
                        if (distrParam1 < 0)
                            distrParam1 = rand.Next(2);

                        x = rand.Next(gl_Width);

                        if (distrParam1 == 0)
                        {
                            y = myUtils.randomChance(rand, 1, 2)
                                        ? gl_y0 - 200
                                        : gl_y0 + 200;
                        }
                        else
                        {
                            y = myUtils.randomChance(rand, 1, 2)
                                    ? myUtils.randomChance(rand, 1, 2)
                                        ? gl_y0 - 200
                                        : gl_y0 + 200
                                    : rand.Next(gl_Height);
                        }
                    }
                    break;

                // Random x, y forms several horizontal lines
                case 4:
                    {
                        if (distrParam2 < 0)
                            distrParam2 = 3 + rand.Next(100);

                        x = rand.Next(gl_Width);
                        y = rand.Next(gl_Height);
                        y -= y % distrParam2;
                    }
                    break;

                // x and y forms several vertical/horizontal lines
                case 5:
                    {
                        if (distrParam2 < 0)
                            distrParam2 = 3 + rand.Next(100);

                        x = rand.Next(gl_Width);
                        y = rand.Next(gl_Height);

                        switch (rand.Next(2))
                        {
                            case 0: x -= x % distrParam2; break;
                            case 1: y -= y % distrParam2; break;
                        }
                    }
                    break;

                // Ring, Circle
                case 6:
                    {
                        // Radius
                        if (distrParam1 < 0)
                            distrParam1 = 100 + rand.Next(gl_y0);

                        // Ring Width
                        if (distrParam2 < 0)
                            distrParam2 = 1 + rand.Next(99);

                        // Ring vs Circle
                        if (distrParam3 < 0)
                            distrParam3 = rand.Next(2);

                        float theta = myUtils.randFloat(rand) * TWO_PI;

                        if (distrParam3 == 0)
                        {
                            // Ring
                            x = gl_x0 + (float)Math.Sin(theta) * distrParam1 + rand.Next(distrParam2);
                            y = gl_y0 + (float)Math.Cos(theta) * distrParam1 + rand.Next(distrParam2);
                        }
                        else
                        {
                            // Circle
                            x = gl_x0 + (float)Math.Sin(theta) * rand.Next(distrParam1);
                            y = gl_y0 + (float)Math.Cos(theta) * rand.Next(distrParam1);
                        }
                    }
                    break;
            }

            softenCoords();

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void getHeavyParticleColor()
        {
            A = 1;

            if (attractorColorMode < 0)
                attractorColorMode = rand.Next(4);

            switch (attractorColorMode)
            {
                // Totally Random
                case 0:
                    R = myUtils.randFloat(rand);
                    G = myUtils.randFloat(rand);
                    B = myUtils.randFloat(rand);
                    break;

                // All Black
                case 1:
                    R = G = B = 0;
                    break;

                // All Black -- Ext
                case 2:
                    R = G = B = gl_R = gl_B = gl_G = 0;
                    break;

                // R - G - B
                case 3:
                    switch (rand.Next(3))
                    {
                        case 0: R = 1; G = 0; B = 0; break;
                        case 1: R = 0; G = 1; B = 0; break;
                        case 2: R = 0; G = 0; B = 1; break;
                    }
                    break;
            }
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void setGlobalColor()
        {
            if (attractorColorMode == 2)
            {
                //System.Diagnostics.Trace.WriteLine($" ===> attractorColorMode is changing color");

                if (globalColorStage == 0)
                {
                    gl_R = myUtils.randFloat(rand);
                    gl_G = myUtils.randFloat(rand);
                    gl_B = myUtils.randFloat(rand);
                }

                for (int i = globalColorStage; i < n; i++)
                {
                    var atr = list[i] as thisClass;

                    globalColorStage = i + 1;

                    atr.R = gl_R;
                    atr.G = gl_B;
                    atr.B = gl_G;

                    if (globalColorStage != n)
                    {
                        globalColorTtl = 666;
                        return;
                    }

                    globalColorStage = 0;
                }
            }

            globalColorTtl = 10000 + rand.Next(5000);
        }

        // ---------------------------------------------------------------------------------------------------------------
    }
};
