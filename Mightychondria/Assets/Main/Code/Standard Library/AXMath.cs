using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using System;
namespace Candelum
{
    /// <summary>
    /// Useful graphing functions
    /// </summary>
    public struct Mathx
    {
        /// <summary>
        /// Distance between two points in 2D space
        /// </summary>
        /// <param name="point1"></param>
        /// <param name="point2"></param>
        /// <returns></returns>
        public static float dist(Vector2 point1, Vector2 point2)
        {
            return Mathf.Sqrt(Mathf.Pow(point1.x - point2.x, 2) + Mathf.Pow(point1.y - point2.y, 2));
        }
        /// <summary>
        /// Midpoint between two point in 2D space
        /// </summary>
        /// <param name="point1"></param>
        /// <param name="point2"></param>
        /// <returns></returns>
        public static Vector2 mpoint(Vector2 point1, Vector2 point2)
        {
            return new Vector2((point1.x + point2.x) / 2,(point1.y + point2.y) / 2);
        }
        /// <summary>
        /// Pythagorean thm. for leg side
        /// </summary>
        /// <param name="ab"></param>
        /// <param name="c"></param>
        /// <returns></returns>
        public static float pythab(float ab, float c)
        {
            return Mathf.Sqrt(Mathf.Pow(c,2) - Mathf.Pow(ab, 2));
        }
        /// <summary>
        /// Pythagorean thm. for hypotenuse
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        public static float pythc(float a, float b)
        {
            return Mathf.Sqrt(Mathf.Pow(a, 2) + Mathf.Pow(b, 2));
        }
        /// <summary>
        /// The slope of two points
        /// </summary>
        /// <param name="point1"></param>
        /// <param name="point2"></param>
        /// <returns></returns>
        public static Vector2 slope(Vector2 point1, Vector2 point2)
        {
            return new Vector2(point2.y - point1.y, point2.x - point1.x);
        }
        /// <summary>
        /// Finds the GCF (GCD) of 2 numbers
        /// </summary>
        /// <param name="a"></param>
        /// <param name="b"></param>
        /// <returns></returns>
        public static float gcf(float a, float b)
        {
            float Remainder;
            while (b != 0)
            {
                Remainder = a % b;
                a = b;
                b = Remainder;
            }

            return a;
        }
    }
    /// <summary>
    /// Represents a line in 2D space
    /// </summary>
    public class Line
    {
        public Line(Vector2 point1, Vector2 point2)
        {
            Point1 = point1;
            Point2 = point2;
        }
        //private bool pointSlope;
        private Vector2 Point1;
        private Vector2 Point2;
        public Vector2 MidPoint()
        {
            return Mathx.mpoint(Point1, Point2);
        }
        public float Length()
        {
            return Mathx.dist(Point1, Point2);
        }
        public Vector2 Slope()
        {
            return Mathx.slope(Point1, Point2);
        }
    }
}