using GLFW;
using System.Numerics;
using static OpenGL.GL;


/*
    - Warped gravity, vectorized
*/


namespace my
{
    using thisClass = my.myObj_1620;

    public class myObj_1620 : myObject
    {
        // Priority
        public static int Priority => 999910;
		public static System.Type Type => typeof(thisClass);

        const float TWO_PI = 6.28318530718f;

        // --- Vectorization ---------------------------------------------------------------------------------------------

        // Attractors
        public static float[]? X = null, Y = null, Mass = null, Size = null;

        // Small particles
        public static float[]? x = null, y = null, dx = null, dy = null, mass = null, size = null;

        // ---------------------------------------------------------------------------------------------------------------

        private int ttl;
        private float A, R, G, B, angle = 0, dAngle, totalPull;
        private float weightedR, weightedG, weightedB;

        private static bool usePredefinedPts = false, useRandMass = false;
        private static int N = 0, n = 0, shape = 0, gravMode = 0, distribMode = -1, frameSkipper = 1, attractorColorMode = -1;
        private static int distrParam1 = -1, distrParam2 = -1, distrParam3 = -1, distrParam4 = -1;
        private static int globalColorStage = 0, globalColorTtl = 0;
        private static float gl_R = 0, gl_G = 0, gl_B = 0;
        private static float dimAlpha = 0.05f;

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

                // Pad arrays to the next multiple of Vector<float>.Count to avoid out-of-bounds reads
                int vectorSize = Vector<float>.Count;
                int paddedCount = (N + vectorSize - 1) / vectorSize * vectorSize;
                N = paddedCount;

                n = 3 + rand.Next(7);
                n = 5;

                frameSkipper = 1;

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
            doClearBuffer = true;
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
                            $"frameSkipper : {frameSkipper}\n";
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
            // Attractors
            X = new float[n];
            Y = new float[n];
            Mass = new float[n];
            Size = new float[n];

            for (int id = 0; id < n; id++)
            {
                if (usePredefinedPts)
                {
                    float[] arrX = { gl_x0 - 1000, gl_x0 - 500, gl_x0, gl_x0 + 500, gl_x0 + 1000, gl_x0, gl_x0, 8, 9, 0 };
                    float[] arrY = { gl_y0, gl_y0, gl_y0, gl_y0, gl_y0, gl_y0 - 500, gl_y0 + 500, gl_y0, gl_y0, gl_y0 };

                    X[id] = arrX[id];
                    Y[id] = arrY[id];
                }
                else
                {
                    X[id] = rand.Next(gl_Width);
                    Y[id] = rand.Next(gl_Height);
                }

                Size[id] = 3;
                Mass[id] = 1000 + (useRandMass ? rand.Next(3333) : 0);
                Mass[id] = 3333;

                getHeavyParticleColor();
            }

            // Small particles
            x = new float[N];
            y = new float[N];
            dx = new float[N];
            dy = new float[N];
            mass = new float[N];
            size = new float[N];

            for (int id = 0; id < N; id++)
            {
                dx[id] = 0;
                dy[id] = 0;

                size[id] = 0.5f;
                mass[id] = 1.0f;

                setInitialDistribution(id);
            }

            return;
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Move()
        {
            //System.Diagnostics.Trace.WriteLine($"max dist = {max_dist}");
        }

        protected void Move(int idUseless)
        {
            int vectorSize = Vector<float>.Count;
            int chunkCount = N / vectorSize;        // Total padded SIMD chunks

            float G = 0.00001f;
            //G = 2.0f; // for dist^3
            var vSoftening = new Vector<float>(1e-4f);
            var vG = new Vector<float>(G);

            // Parallelize across chunks of small particles for multi-core scaling
            Parallel.For(0, chunkCount, chunkIndex =>
            {
                int i = chunkIndex * vectorSize;

                // Load a SIMD chunk of small particles
                var vX = new Vector<float>(x, i);
                var vY = new Vector<float>(y, i);
                var vDx = new Vector<float>(dx, i);
                var vDy = new Vector<float>(dy, i);

                var vAccX = Vector<float>.Zero;
                var vAccY = Vector<float>.Zero;

                // Loop over the attractors
                for (int attr = 0; attr < n; attr++)
                {
                    // Broadcast attractor's properties across all SIMD lanes
                    var vBaseX = new Vector<float>(X[attr]);
                    var vBaseY = new Vector<float>(Y[attr]);
                    var vBaseG_Mass = new Vector<float>(G * Mass[attr]);

                    var vDiffX = vBaseX - vX;
                    var vDiffY = vBaseY - vY;

                    var vDistSq = (vDiffX * vDiffX) + (vDiffY * vDiffY) + vSoftening;
                    var vDist = Vector.SquareRoot(vDistSq);
                    var vInvDistCube = Vector<float>.One / (vDistSq * vDist);

                    //var vFactor = vBaseG_Mass * vInvDistCube;
                    var vFactor = vBaseG_Mass / vDist;

                    vAccX += vDiffX * vFactor;
                    vAccY += vDiffY * vFactor;
                }

                // Update velocities and positions in the same pass (fused loop)
                vDx += vAccX;
                vDy += vAccY;

                vX += vDx;
                vY += vDy;

                // Write updated vectors back to memory once per chunk
                vDx.CopyTo(dx, i);
                vDy.CopyTo(dy, i);
                vX.CopyTo(x, i);
                vY.CopyTo(y, i);
            });
        }

        // ---------------------------------------------------------------------------------------------------------------

        protected override void Show()
        {
        }

        protected void Show(int id)
        {
            float size2x = size[id] * 2;

            myPrimitive._RectangleInst.setInstanceCoords(x[id] - size[id], y[id] - size[id], size2x, size2x);
            myPrimitive._RectangleInst.setInstanceColor(0.5f, 0.5f, 1.0f, 0.1f);
            myPrimitive._RectangleInst.setInstanceAngle(0);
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
            myPrimitive.init_ScrDimmer();
            base.initShapes(shape, N, 0);

            grad = new myScreenGradient();
            grad.SetRandomColors(rand, 0.2f);
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void setInitialDistribution(int id)
        {
            void softenCoords() {
                x[id] += myUtils.randFloatSigned(rand);
                y[id] += myUtils.randFloatSigned(rand);
            }

            x[id] = rand.Next(gl_Width);
            y[id] = rand.Next(gl_Height);

            //softenCoords();
        }

        // ---------------------------------------------------------------------------------------------------------------

        private void getHeavyParticleColor()
        {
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
