using GLFW;
using System.Numerics;
using static OpenGL.GL;
using static System.Runtime.InteropServices.JavaScript.JSType;


/*
    - Warped gravity, vectorized
*/


namespace my
{
    using thisClass = my.myObj_1620;

    public class myObj_1620 : myObject
    {
        // Priority
        public static int Priority => 9910;
		public static System.Type Type => typeof(thisClass);

        const float TWO_PI = 6.28318530718f;

        struct AttractorState
        {
            public int ttl;
            public float angle;
            public float dAngle;
        }

        private static AttractorState[] attrState = null;

        // --- Vectorization (using Structure of Arrays (SoA) pattern) ---------------------------------------------------

        // Attractors
        private static float[] X = null, Y = null, Mass = null, Size = null;
        private static float[] R = null, G = null, B = null;
        private static float[] colorAbsorptionRate = null;

        // Small particles
        private static float[] x = null, y = null, dx = null, dy = null, mass = null, size = null;
        private static float[] r = null, g = null, b = null, a = null;

        // ---------------------------------------------------------------------------------------------------------------

        private static bool useRandMass = false;
        private static int N = 0, n = 0, gravMode = 0, ownGravMode = 1, distribMode = -1, attractorColorMode = -1, attractorDistribMode = -1;
        private static int distrParam1 = -1, distrParam2 = -1, distrParam3 = -1, distrParam4 = -1, predefinedPtsMode = -1;
        private static int globalColorStage = 0, globalColorTtl = 0, vectorSize = 0, chunkCount = 0;
        private static float gl_R = 0, gl_G = 0, gl_B = 0;

        private static myScreenGradient grad = null;

        // ---------------------------------------------------------------------------------------------------------------

        public myObj_1620()
        {
            generateNew();
        }

        // ---------------------------------------------------------------------------------------------------------------

        // One-time global initialization
        protected override void initGlobal()
        {
            // Global unmutable constants
            {
                N = 250 * 1000 * 4;

                // Pad N to the next multiple of Vector<float>.Count to avoid out-of-bounds reads
                vectorSize = Vector<float>.Count;
                int paddedCount = (N + vectorSize - 1) / vectorSize * vectorSize;
                N = paddedCount;

                // Set to 25, but this number will be changed
                n = 25;

                gravMode = rand.Next(4);
                predefinedPtsMode = myUtils.randomChance(rand, 1, 3) ? rand.Next(2) : -1;
                useRandMass = myUtils.randomChance(rand, 1, 3);
                globalColorTtl = 10000;

                attractorDistribMode = rand.Next(7);

                switch (rand.Next(3))
                {
                    case 0: n = 3 + rand.Next( 7); break;
                    case 1: n = 3 + rand.Next(14); break;
                    case 2: n = 3 + rand.Next(21); break;
                }

                switch (predefinedPtsMode)
                {
                    case 0: n = 5; break;
                    case 1: n = 7; break;
                }

                switch (gravMode)
                {
                    case 0: ownGravMode = 0; break;
                    case 1: ownGravMode = 1; break;
                    case 2: ownGravMode = 2; break;
                    case 3: ownGravMode = rand.Next(3); break;
                }

                // Never change it anymore!
                chunkCount = N / vectorSize;
            }

            initLocal();
        }

        // ---------------------------------------------------------------------------------------------------------------

        // One-time local initialization
        private void initLocal()
        {
            doClearBuffer = true;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override string CollectCurrentInfo(ref int width, ref int height)
        {
            height = 600;

            string str = $"Obj = {Type}\n\n"                               +
                            $"N : {N.ToString("#,##0")}\n"                 + 
                            $"n : {n}\n"                                   +
                            $"gravMode : {gravMode}\n"                     +
                            $"distribMode : {distribMode}\n"               +
                            $"attractorColorMode : {attractorColorMode}\n" +
                            $"predefinedPtsMode : {predefinedPtsMode}\n"   +
                            $"useRandMass : {useRandMass}\n"
                ;
            return str;
        }

        // ---------------------------------------------------------------------------------------------------------------

        // 
        protected override void setNextMode()
        {
            initLocal();

            // Reset these to make sure it reinitializes again
            attractorColorMode = -1;
            distribMode = -1;
            globalColorStage = 0;
            gl_R = gl_G = gl_G = 0;

            gravMode = rand.Next(4);
            attractorDistribMode = rand.Next(7);
            useRandMass = myUtils.randomChance(rand, 1, 3);

            switch (gravMode)
            {
                case 0: ownGravMode = 0; break;
                case 1: ownGravMode = 1; break;
                case 2: ownGravMode = 2; break;
                case 3: ownGravMode = rand.Next(3); break;
            }

            for (int id = 0; id < n; id++)
            {
                getAttractorDistribution(id);
                getHeavyParticleColor(id);

                Mass[id] = 1000 + (useRandMass ? rand.Next(3333) : 0);

                // Negative mass will repel particles
                if (myUtils.randomChance(rand, 1, 8))
                    Mass[id] *= -1;
            }

            for (int id = 0; id < N; id++)
            {
                dx[id] = 0;
                dy[id] = 0;

                size[id] = 0.5f;
                mass[id] = 1.0f;

                r[id] = myUtils.randFloat(rand);
                g[id] = myUtils.randFloat(rand);
                b[id] = myUtils.randFloat(rand);
                a[id] = 0.1f;

                setInitialDistribution(id);
            }
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void generateNew()
        {
            // Attractors
            attrState = new AttractorState[n];

            X = new float[n];
            Y = new float[n];
            Mass = new float[n];
            Size = new float[n];
            R = new float[n];
            G = new float[n];
            B = new float[n];
            colorAbsorptionRate = new float[n];

            for (int id = 0; id < n; id++)
            {
                getAttractorDistribution(id);

                attrState[id].angle = 0;
                attrState[id].dAngle = myUtils.randFloatSigned(rand, 0.01f) * 0.1f;
                attrState[id].ttl = 10000 + rand.Next(12345);

                Size[id] = 3;
                Mass[id] = 1000 + (useRandMass ? rand.Next(3333) : 0);

                // Negative mass will repel particles
                if (myUtils.randomChance(rand, 1, 8))
                    Mass[id] *= -1;

                colorAbsorptionRate[id] = 10;

                switch (rand.Next(4))
                {
                    case 0: colorAbsorptionRate[id] += rand.Next(  10); break;
                    case 1: colorAbsorptionRate[id] += rand.Next( 100); break;
                    case 2: colorAbsorptionRate[id] += rand.Next(1000); break;
                    case 3: colorAbsorptionRate[id] += rand.Next(3000); break;
                }

                getHeavyParticleColor(id);
            }

            // Small particles
            x = new float[N];
            y = new float[N];
            dx = new float[N];
            dy = new float[N];
            mass = new float[N];
            size = new float[N];
            r = new float[N];
            g = new float[N];
            b = new float[N];
            a = new float[N];

            for (int id = 0; id < N; id++)
            {
                dx[id] = 0;
                dy[id] = 0;

                size[id] = 0.5f;
                mass[id] = 1.0f;

                r[id] = myUtils.randFloat(rand);
                g[id] = myUtils.randFloat(rand);
                b[id] = myUtils.randFloat(rand);
                a[id] = 0.1f;

                setInitialDistribution(id);
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected void Move(int idUseless)
        {
            //System.Diagnostics.Trace.WriteLine($"max dist = {max_dist}");

            if (--globalColorTtl == 0)
                setGlobalColor();

            // Initial loop over the attractors one by one
            for (int attr = 0; attr < n; attr++)
            {
                attrState[attr].angle += attrState[attr].dAngle;

                if (--attrState[attr].ttl == 0)
                {
                    X[attr] = rand.Next(gl_Width);
                    Y[attr] = rand.Next(gl_Height);
                    attrState[attr].ttl = 10000 + rand.Next(12345);
                    Mass[attr] = 1000 + (useRandMass ? rand.Next(3333) : 0);
                }
            }

            switch (ownGravMode)
            {
                case 0: func1(); break;
                case 1: func2(); break;
                case 2: func3(); break;
            }
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected void Show(int id)
        {
            // This can be done faster:
            //
            // Option 1: Keep Separate Buffers in OpenGL(Fastest — Zero CPU Overhead)
            // Before writing SIMD transpose code, note that OpenGL does not require instance attributes to be interleaved in a single array.
            // - Create separate Vertex Buffer Objects(VBOs) for R, G, B, and A(or pack them into one uint[] array as RGBA8).
            // - Call glVertexAttribDivisor(location, 1) on each attribute.
            // - Upload your arrays directly with glBufferSubData: 0 CPU conversion time.
            //
            // Option 2: Vectorized 4x4 Transpose in C# (If You Must Interleave)

            if (id < n)
            {
                float size2x = Size[id] * 2;

                myPrimitive._RectangleInst.setInstanceCoords(X[id] - Size[id], Y[id] - Size[id], size2x, size2x);
                myPrimitive._RectangleInst.setInstanceColor(R[id], G[id], B[id], 0.9f);
                myPrimitive._RectangleInst.setInstanceAngle(attrState[id].angle);
            }
            else
            {
                float size2x = size[id] * 2;

                myPrimitive._RectangleInst.setInstanceCoords(x[id] - size[id], y[id] - size[id], size2x, size2x);
                myPrimitive._RectangleInst.setInstanceColor(r[id], g[id], b[id], a[id]);
                myPrimitive._RectangleInst.setInstanceAngle(0);
            }
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Process(Window window)
        {
            initShapes();
            clearScreenSetup(doClearBuffer, 0.1f);

            while (!Glfw.WindowShouldClose(window))
            {
                Glfw.SwapInterval(0);

                processInput(window);

                // Swap fore/back framebuffers, and poll for operating system events.
                Glfw.SwapBuffers(window);
                Glfw.PollEvents();

                // Dim screen
                {
                    glClear(GL_COLOR_BUFFER_BIT);
                    grad.Draw();
                }

                // Render Frame
                {
                    inst.ResetBuffer();

                    for (int i = 0; i < N; i++)
                    {
                        Show(i);
                    }

                    Move(0);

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
            base.initShapes(0, N, 0);

            grad = new myScreenGradient();
            grad.SetRandomColors(rand, 0.2f);
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void setInitialDistribution(int id)
        {
            void softenCoords()
            {
                x[id] += myUtils.randFloatSigned(rand);
                y[id] += myUtils.randFloatSigned(rand);
            }

            if (distribMode < 0)
            {
                distribMode = rand.Next(8);
                distrParam1 = distrParam2 = distrParam3 = distrParam4 = -1;
            }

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
                            x[id] = rand.Next(gl_Width);
                            y[id] = rand.Next(gl_Height);
                        }
                        else if (distrParam1 == 1)
                        {
                            x[id] = rand.Next(gl_Width);
                            y[id] = rand.Next(gl_Width) - gl_Width / 4;
                        }
                        else
                        {
                            x[id] = distrParam2 / 2 + rand.Next(gl_Width - distrParam2);
                            y[id] = distrParam2 / 2 + rand.Next(gl_Height - distrParam2);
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

                        x[id] = rand.Next(distrParam1) + distrParam3;
                        y[id] = rand.Next(distrParam2) + distrParam4;
                    }
                    break;

                // Random x, y fills the center stripe
                case 2:
                    {
                        if (distrParam1 < 0)
                            distrParam1 = 3 + rand.Next(666);

                        x[id] = rand.Next(gl_Width);
                        y[id] = gl_y0 - distrParam1 / 2 + rand.Next(distrParam1);
                    }
                    break;

                // Random x, y forms 2 horizontal lines
                case 3:
                    {
                        if (distrParam1 < 0)
                            distrParam1 = rand.Next(2);

                        x[id] = rand.Next(gl_Width);

                        if (distrParam1 == 0)
                        {
                            y[id] = myUtils.randomChance(rand, 1, 2)
                                        ? gl_y0 - 200
                                        : gl_y0 + 200;
                        }
                        else
                        {
                            y[id] = myUtils.randomChance(rand, 1, 2)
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

                        x[id] = rand.Next(gl_Width);
                        y[id] = rand.Next(gl_Height);
                        y[id] -= y[id] % distrParam2;
                    }
                    break;

                // x and y forms several vertical/horizontal lines
                case 5:
                    {
                        if (distrParam2 < 0)
                            distrParam2 = 3 + rand.Next(100);

                        x[id] = rand.Next(gl_Width);
                        y[id] = rand.Next(gl_Height);

                        switch (rand.Next(2))
                        {
                            case 0: x[id] -= x[id] % distrParam2; break;
                            case 1: y[id] -= y[id] % distrParam2; break;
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
                            x[id] = gl_x0 + (float)Math.Sin(theta) * distrParam1 + rand.Next(distrParam2);
                            y[id] = gl_y0 + (float)Math.Cos(theta) * distrParam1 + rand.Next(distrParam2);
                        }
                        else
                        {
                            // Circle
                            x[id] = gl_x0 + (float)Math.Sin(theta) * rand.Next(distrParam1);
                            y[id] = gl_y0 + (float)Math.Cos(theta) * rand.Next(distrParam1);
                        }
                    }
                    break;

                // Outside of the screen
                case 7:
                    {
                        // Radius
                        if (distrParam1 < 0)
                            distrParam1 = 200 + rand.Next(300);

                        float theta = myUtils.randFloat(rand) * TWO_PI;
                        int rad2 = 900 + rand.Next(999);

                        x[id] += gl_x0 + (float)Math.Sin(theta) * (distrParam1 + rad2);
                        y[id] += gl_y0 + (float)Math.Cos(theta) * (distrParam1 + rad2);
                    }
                    break;
            }

            softenCoords();

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void getHeavyParticleColor(int id)
        {
            if (attractorColorMode < 0)
                attractorColorMode = rand.Next(7);

            switch (attractorColorMode)
            {
                // Totally Random
                case 0:
                    R[id] = myUtils.randFloat(rand);
                    G[id] = myUtils.randFloat(rand);
                    B[id] = myUtils.randFloat(rand);
                    break;

                // All Black
                case 1:
                    R[id] = G[id] = B[id] = 0;
                    break;

                // All Black, but later on will change
                case 2:
                    R[id] = G[id] = B[id] = gl_R = gl_B = gl_G = 0;
                    break;

                // Single light color
                case 3:
                    {
                        if (gl_R + gl_G + gl_G == 0)
                        {
                            do {
                                gl_R = myUtils.randFloat(rand);
                                gl_G = myUtils.randFloat(rand);
                                gl_B = myUtils.randFloat(rand);
                            }
                            while (gl_R + gl_G + gl_G < 1.5f);
                        }

                        R[id] = gl_R;
                        G[id] = gl_G;
                        B[id] = gl_B;
                    }
                    break;

                // Single dark color
                case 4:
                    {
                        if (gl_R + gl_G + gl_G == 0)
                        {
                            do {
                                gl_R = myUtils.randFloat(rand);
                                gl_G = myUtils.randFloat(rand);
                                gl_B = myUtils.randFloat(rand);
                            }
                            while (gl_R + gl_G + gl_G > 1.0f);
                        }

                        R[id] = gl_R;
                        G[id] = gl_G;
                        B[id] = gl_B;
                    }
                    break;

                // Random Light
                case 5:
                    {
                        do {
                            R[id] = myUtils.randFloat(rand);
                            G[id] = myUtils.randFloat(rand);
                            B[id] = myUtils.randFloat(rand);
                        }
                        while (R[id] + G[id] + B[id] < 1.5f);
                    }
                    break;

                // Random Dark
                case 6:
                    {
                        do {
                            R[id] = myUtils.randFloat(rand);
                            G[id] = myUtils.randFloat(rand);
                            B[id] = myUtils.randFloat(rand);
                        }
                        while (R[id] + G[id] + B[id] > 1.0f);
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
                    globalColorStage = i + 1;

                    R[i] = gl_R;
                    G[i] = gl_B;
                    B[i] = gl_G;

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

        private void getAttractorDistribution(int id)
        {
            if (predefinedPtsMode >= 0)
            {
                switch (predefinedPtsMode)
                {
                    // n = 5
                    case 0:
                        {
                            float[] arrX = { gl_x0 - 1000, gl_x0 - 500, gl_x0, gl_x0 + 500, gl_x0 + 1000 };
                            float[] arrY = { gl_y0,        gl_y0,       gl_y0, gl_y0,       gl_y0        }; 
                            X[id] = arrX[id];
                            Y[id] = arrY[id];
                        }
                        break;

                    // n = 7
                    case 1:
                        {
                            float[] arrX = { gl_x0 - 1000, gl_x0 - 500, gl_x0, gl_x0 + 500, gl_x0 + 1000, gl_x0,       gl_x0       };
                            float[] arrY = { gl_y0,        gl_y0,       gl_y0, gl_y0,       gl_y0,        gl_y0 - 500, gl_y0 + 500 };
                            X[id] = arrX[id];
                            Y[id] = arrY[id];
                        }
                        break;
                }
            }
            else
            {
                switch (attractorDistribMode)
                {
                    // Random distribution, offset 100 from borders
                    case 0: case 1: case 2: case 3: case 4:
                        {
                            X[id] = rand.Next(gl_Width  - 200) + 100;
                            Y[id] = rand.Next(gl_Height - 200) + 100;
                        }
                        break;

                    // Circular distribution
                    case 5:
                        {
                            float theta = (TWO_PI / n) * id;
                            X[id] = gl_x0 + 666 * (float)Math.Sin(theta);
                            Y[id] = gl_y0 + 666 * (float)Math.Cos(theta);
                        }
                        return;

                    // Circular distribution, one in the center
                    case 6:
                        {
                            if (id == 0)
                            {
                                X[id] = gl_x0;
                                Y[id] = gl_y0;
                            }
                            else
                            {
                                float theta = (TWO_PI / (n - 1)) * id;
                                X[id] = gl_x0 + 666 * (float)Math.Sin(theta);
                                Y[id] = gl_y0 + 666 * (float)Math.Cos(theta);
                            }
                        }
                        return;
                }
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void func1()
        {
            float Grav = 0.00001f;

            var vSoftening = new Vector<float>(1e-4f);
            var vG = new Vector<float>(Grav);

            var vNul = Vector<float>.Zero;
            var vOne = Vector<float>.One;

            // Parallelize across chunks of small particles for multi-core scaling
            System.Threading.Tasks.Parallel.For(0, chunkCount, chunkIndex =>
            {
                int i = chunkIndex * vectorSize;

                // Load a SIMD chunk of small particles
                var vX = new Vector<float>(x, i);
                var vY = new Vector<float>(y, i);
                var vDx = new Vector<float>(dx, i);
                var vDy = new Vector<float>(dy, i);

                var vR = new Vector<float>(r, i);
                var vG = new Vector<float>(g, i);
                var vB = new Vector<float>(b, i);

                var vAccX = Vector<float>.Zero;
                var vAccY = Vector<float>.Zero;

                // Register-only accumulators (no need for external arrays!)
                var vTotalWeight = Vector<float>.Zero;
                var vWeightedR = Vector<float>.Zero;
                var vWeightedG = Vector<float>.Zero;
                var vWeightedB = Vector<float>.Zero;

                // Loop over the attractors one by one
                for (int attr = 0; attr < n; attr++)
                {
                    // Broadcast attractor's properties across all SIMD lanes
                    var vBaseX = new Vector<float>(X[attr]);
                    var vBaseY = new Vector<float>(Y[attr]);
                    var vBaseM = new Vector<float>(Mass[attr]);

                    // Attractor Colors
                    var vBaseR = new Vector<float>(R[attr]);
                    var vBaseG = new Vector<float>(G[attr]);
                    var vBaseB = new Vector<float>(B[attr]);
                    var vColorAbsorbtionRate = new Vector<float>(colorAbsorptionRate[attr]);

                    var vBaseG_Mass = vBaseM * Grav;
                    var vDiffX = vBaseX - vX;
                    var vDiffY = vBaseY - vY;

                    var vDistSq = (vDiffX * vDiffX) + (vDiffY * vDiffY) + vSoftening;

                    var vDistInv = Vector<float>.One / Vector.SquareRoot(vDistSq);
                    var vFactor = vBaseG_Mass * vDistInv;

                    vAccX += vDiffX * vFactor;
                    vAccY += vDiffY * vFactor;

                    // Accumulate color weighted by (grav_force * attractorAbsorptionRate)
                    {
                        var vWeight = vFactor * vColorAbsorbtionRate;
                        vTotalWeight += vWeight;

                        vWeightedR += vWeight * new Vector<float>(R[attr]);
                        vWeightedG += vWeight * new Vector<float>(G[attr]);
                        vWeightedB += vWeight * new Vector<float>(B[attr]);
                    }
                }

                // Update velocities and positions in the same pass (fused loop)
                {
                    vDx += vAccX;
                    vDy += vAccY;

                    vX += vDx;
                    vY += vDy;
                }

                // Final Color Blend (Branchless SIMD)
                {
                    // Mask of particles where vTotalWeight > 0
                    var hasPullMask = Vector.GreaterThan(vTotalWeight, vNul);

                    // Avoid division by zero by replacing 0 weights with 1.0f before dividing
                    var safeWeight = Vector.ConditionalSelect(hasPullMask, vTotalWeight, vOne);
                    var invTotalWeight = vOne / safeWeight;

                    var targetR = vWeightedR * invTotalWeight;
                    var targetG = vWeightedG * invTotalWeight;
                    var targetB = vWeightedB * invTotalWeight;

                    // Clamp blend to [0.0f, 1.0f]
                    var blend = Vector.Max(vNul, Vector.Min(vOne, vTotalWeight));

                    // Zero out blend for any particle that had 0 pull
                    blend = Vector.ConditionalSelect(hasPullMask, blend, vNul);

                    // Lerp toward target and store
                    vR += (targetR - vR) * blend;
                    vG += (targetG - vG) * blend;
                    vB += (targetB - vB) * blend;
                }

                // Write updated vectors back to memory once per chunk
                {
                    vDx.CopyTo(dx, i);
                    vDy.CopyTo(dy, i);
                     vX.CopyTo(x, i);
                     vY.CopyTo(y, i);
                     vR.CopyTo(r, i);
                     vG.CopyTo(g, i);
                     vB.CopyTo(b, i);
                }
            });

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        // for dist^3
        private void func2()
        {
            float Grav = 1.0f;

            var vSoftening = new Vector<float>(1e-4f);
            var vG = new Vector<float>(Grav);

            var vNul = Vector<float>.Zero;
            var vOne = Vector<float>.One;

            // Parallelize across chunks of small particles for multi-core scaling
            System.Threading.Tasks.Parallel.For(0, chunkCount, chunkIndex =>
            {
                int i = chunkIndex * vectorSize;

                // Load a SIMD chunk of small particles
                var vX = new Vector<float>(x, i);
                var vY = new Vector<float>(y, i);
                var vDx = new Vector<float>(dx, i);
                var vDy = new Vector<float>(dy, i);

                var vR = new Vector<float>(r, i);
                var vG = new Vector<float>(g, i);
                var vB = new Vector<float>(b, i);

                var vAccX = Vector<float>.Zero;
                var vAccY = Vector<float>.Zero;

                // Register-only accumulators (no need for external arrays!)
                var vTotalWeight = Vector<float>.Zero;
                var vWeightedR = Vector<float>.Zero;
                var vWeightedG = Vector<float>.Zero;
                var vWeightedB = Vector<float>.Zero;

                // Loop over the attractors one by one
                for (int attr = 0; attr < n; attr++)
                {
                    // Broadcast attractor's properties across all SIMD lanes
                    var vBaseX = new Vector<float>(X[attr]);
                    var vBaseY = new Vector<float>(Y[attr]);
                    var vBaseM = new Vector<float>(Mass[attr]);

                    // Attractor Colors
                    var vBaseR = new Vector<float>(R[attr]);
                    var vBaseG = new Vector<float>(G[attr]);
                    var vBaseB = new Vector<float>(B[attr]);
                    var vColorAbsorbtionRate = new Vector<float>(colorAbsorptionRate[attr]);

                    var vBaseG_Mass = vBaseM * Grav;
                    var vDiffX = vBaseX - vX;
                    var vDiffY = vBaseY - vY;

                    var vDistSq = (vDiffX * vDiffX) + (vDiffY * vDiffY) + vSoftening;

                    // (1 / dist^3)
                    var vInvDistCube = Vector<float>.One / (vDistSq * Vector.SquareRoot(vDistSq));
                    var vFactor = vBaseG_Mass * vInvDistCube;

                    vAccX += vDiffX * vFactor;
                    vAccY += vDiffY * vFactor;

                    // Accumulate color weighted by (grav_force * attractorAbsorptionRate)
                    {
                        var vWeight = vFactor * vColorAbsorbtionRate;
                        vTotalWeight += vWeight;

                        vWeightedR += vWeight * new Vector<float>(R[attr]);
                        vWeightedG += vWeight * new Vector<float>(G[attr]);
                        vWeightedB += vWeight * new Vector<float>(B[attr]);
                    }
                }

                // Update velocities and positions in the same pass (fused loop)
                {
                    vDx += vAccX;
                    vDy += vAccY;

                    vX += vDx;
                    vY += vDy;
                }

                // Final Color Blend (Branchless SIMD)
                {
                    // Mask of particles where vTotalWeight > 0
                    var hasPullMask = Vector.GreaterThan(vTotalWeight, vNul);

                    // Avoid division by zero by replacing 0 weights with 1.0f before dividing
                    var safeWeight = Vector.ConditionalSelect(hasPullMask, vTotalWeight, vOne);
                    var invTotalWeight = vOne / safeWeight;

                    var targetR = vWeightedR * invTotalWeight;
                    var targetG = vWeightedG * invTotalWeight;
                    var targetB = vWeightedB * invTotalWeight;

                    // Clamp blend to [0.0f, 1.0f]
                    var blend = Vector.Max(vNul, Vector.Min(vOne, vTotalWeight));

                    // Zero out blend for any particle that had 0 pull
                    blend = Vector.ConditionalSelect(hasPullMask, blend, vNul);

                    // Lerp toward target and store
                    vR += (targetR - vR) * blend;
                    vG += (targetG - vG) * blend;
                    vB += (targetB - vB) * blend;
                }

                // Write updated vectors back to memory once per chunk
                {
                    vDx.CopyTo(dx, i);
                    vDy.CopyTo(dy, i);
                     vX.CopyTo(x, i);
                     vY.CopyTo(y, i);
                     vR.CopyTo(r, i);
                     vG.CopyTo(g, i);
                     vB.CopyTo(b, i);
                }
            });

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        // for dist^4
        private void func3()
        {
            float Grav = 100.0f;

            var vSoftening = new Vector<float>(1e-4f);
            var vG = new Vector<float>(Grav);

            var vNul = Vector<float>.Zero;
            var vOne = Vector<float>.One;

            // Parallelize across chunks of small particles for multi-core scaling
            System.Threading.Tasks.Parallel.For(0, chunkCount, chunkIndex =>
            {
                int i = chunkIndex * vectorSize;

                // Load a SIMD chunk of small particles
                var vX = new Vector<float>(x, i);
                var vY = new Vector<float>(y, i);
                var vDx = new Vector<float>(dx, i);
                var vDy = new Vector<float>(dy, i);

                var vR = new Vector<float>(r, i);
                var vG = new Vector<float>(g, i);
                var vB = new Vector<float>(b, i);

                var vAccX = Vector<float>.Zero;
                var vAccY = Vector<float>.Zero;

                // Register-only accumulators (no need for external arrays!)
                var vTotalWeight = Vector<float>.Zero;
                var vWeightedR = Vector<float>.Zero;
                var vWeightedG = Vector<float>.Zero;
                var vWeightedB = Vector<float>.Zero;

                // Loop over the attractors one by one
                for (int attr = 0; attr < n; attr++)
                {
                    // Broadcast attractor's properties across all SIMD lanes
                    var vBaseX = new Vector<float>(X[attr]);
                    var vBaseY = new Vector<float>(Y[attr]);
                    var vBaseM = new Vector<float>(Mass[attr]);

                    // Attractor Colors
                    var vBaseR = new Vector<float>(R[attr]);
                    var vBaseG = new Vector<float>(G[attr]);
                    var vBaseB = new Vector<float>(B[attr]);
                    var vColorAbsorbtionRate = new Vector<float>(colorAbsorptionRate[attr]);

                    var vBaseG_Mass = vBaseM * Grav;
                    var vDiffX = vBaseX - vX;
                    var vDiffY = vBaseY - vY;

                    var vDistSq = (vDiffX * vDiffX) + (vDiffY * vDiffY) + vSoftening;

                    // (1 / dist^4)
                    var vInvDistCube = Vector<float>.One / (vDistSq * vDistSq);
                    var vFactor = vBaseG_Mass * vInvDistCube;

                    vAccX += vDiffX * vFactor;
                    vAccY += vDiffY * vFactor;

                    // Accumulate color weighted by (grav_force * attractorAbsorptionRate)
                    {
                        var vWeight = vFactor * vColorAbsorbtionRate;
                        vTotalWeight += vWeight;

                        vWeightedR += vWeight * new Vector<float>(R[attr]);
                        vWeightedG += vWeight * new Vector<float>(G[attr]);
                        vWeightedB += vWeight * new Vector<float>(B[attr]);
                    }
                }

                // Update velocities and positions in the same pass (fused loop)
                {
                    vDx += vAccX;
                    vDy += vAccY;

                    vX += vDx;
                    vY += vDy;
                }

                // Final Color Blend (Branchless SIMD)
                {
                    // Mask of particles where vTotalWeight > 0
                    var hasPullMask = Vector.GreaterThan(vTotalWeight, vNul);

                    // Avoid division by zero by replacing 0 weights with 1.0f before dividing
                    var safeWeight = Vector.ConditionalSelect(hasPullMask, vTotalWeight, vOne);
                    var invTotalWeight = vOne / safeWeight;

                    var targetR = vWeightedR * invTotalWeight;
                    var targetG = vWeightedG * invTotalWeight;
                    var targetB = vWeightedB * invTotalWeight;

                    // Clamp blend to [0.0f, 1.0f]
                    var blend = Vector.Max(vNul, Vector.Min(vOne, vTotalWeight));

                    // Zero out blend for any particle that had 0 pull
                    blend = Vector.ConditionalSelect(hasPullMask, blend, vNul);

                    // Lerp toward target and store
                    vR += (targetR - vR) * blend;
                    vG += (targetG - vG) * blend;
                    vB += (targetB - vB) * blend;
                }

                // Write updated vectors back to memory once per chunk
                {
                    vDx.CopyTo(dx, i);
                    vDy.CopyTo(dy, i);
                    vX.CopyTo(x, i);
                    vY.CopyTo(y, i);
                    vR.CopyTo(r, i);
                    vG.CopyTo(g, i);
                    vB.CopyTo(b, i);
                }
            });

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

    }
};
