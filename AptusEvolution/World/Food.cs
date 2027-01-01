 //   AptusEvolution - An Evolution Simulation
 //   Copyright(C) 2020 - Brendan Price 
 //
 //   This program is free software: you can redistribute it and/or modify
 //   it under the terms of the GNU General Public License as published by
 //   the Free Software Foundation, either version 3 of the License, or
 //   (at your option) any later version.
 //
 //   This program is distributed in the hope that it will be useful,
 //   but WITHOUT ANY WARRANTY; without even the implied warranty of
 //   MERCHANTABILITY or FITNESS FOR A PARTICULAR PURPOSE. See the
 //   GNU General Public License for more details.
 //
 //   You should have received a copy of the GNU General Public License
 //   along with this program. If not, see<https://www.gnu.org/licenses/>.

using Evolution.Replicator;
using System;
using System.Configuration;
using System.Collections.Generic;

namespace Evolution.World
{
    public class Food
    {
        //Steps the simulation takes each second at normal speed, used to turn the expiry time from seconds into steps
        public const int STEPS_PER_SECOND = 60;

        //amount that a standard food item has
        private readonly float m_amount = float.Parse(ConfigurationManager.AppSettings["FoodValueWhenConsumed"]);
        private static volatile int s_foodExpiryTime = Convert.ToInt32(ConfigurationManager.AppSettings["FoodExpiryTimeSeconds"]);

        //Unique Identifier for the Food item
        public Guid m_identifier  = Guid.NewGuid();
        public Position Position { get; }
        public string PosKey { get; set; }

        /// <summary>
        /// Creates a new Food Item at a position
        /// </summary>
        /// <param name="position"></param>
        public Food(Position position)
        {
            Position = position;
            PosKey = GenerateFoodPositionKey(position);
        }

        public Guid Identifier
        {
            get
            {
                return m_identifier;
            }
        }

        public static string GenerateFoodPositionKey(Position pos)
        {
            return pos.X + "-" + pos.Y;
        }

        public static IList<string> GenerateFoodPositionKeys(Position prevPos, Position pos)
        {
            IList<string> keys = new List<string>();
            int stepsX = prevPos.X - pos.X;
            int signFlag = Math.Sign(stepsX);
            if (signFlag == 1) //postive number
            {
                for (int i = 1; i <= stepsX; i++)
                {
                    keys.Add(prevPos.X - i + "-" + prevPos.Y); //moving left, so X decreases
                }
            } else if(signFlag == -1)
            {
                for (int i = -1; i >= stepsX; i--)
                {
                    keys.Add(prevPos.X - i + "-" + prevPos.Y);
                }
            } 

            int stepsY = pos.Y - prevPos.Y;
            signFlag = Math.Sign(stepsY);
            if (signFlag == 1) //postive number
            {
                for (int i = 1; i <= stepsY; i++)
                {
                    keys.Add(prevPos.X + "-" + (prevPos.Y + i));
                }
            }
            else if (signFlag == -1)
            {
                for (int i = -1; i >= stepsY; i--)
                {
                    keys.Add(prevPos.X + "-" + (prevPos.Y + i)); //i is negative here
                }
            }
            
            return keys;

            //for (int i = 1; i <= dist; i++) //TODO should it be like this, or zero? 
            //{
            //    //LEFT, UP, DOWN, RIGHT, NONE
            //    switch (cellDirection)
            //    {
            //        case Propulsion.PositionOnCell.LEFT:
            //            {
            //                keys.Add(pos.X + i + "-" + pos.Y);
            //                break;
            //            }
            //        case Propulsion.PositionOnCell.UP:
            //            {
            //                keys.Add(pos.X + "-" + (pos.Y + i));
            //                break;
            //            }
            //        case Propulsion.PositionOnCell.RIGHT:
            //            {
            //                keys.Add(pos.X - i + "-" + pos.Y);
            //                break;
            //            }
            //        case Propulsion.PositionOnCell.DOWN:
            //            {
            //                keys.Add(pos.X + "-" + (pos.Y - i));
            //                break;
            //            }
            //        default:
            //            {
            //                keys.Add(GenerateFoodPositionKey(pos));
            //                return keys;
            //            }
            //    }
            //}
            //return keys;
        }

        public static IList<string> GenerateFoodPositionKeys(Position pos, Propulsion.PositionOnCell cellDirection, int dist)
        {
            IList<string> keys = new List<string>();
            for(int i = 1; i <= dist; i++) //TODO should it be like this, or zero? 
            {
                //LEFT, UP, DOWN, RIGHT, NONE
                switch (cellDirection)
                {
                    case Propulsion.PositionOnCell.LEFT :
                        {
                            keys.Add(pos.X + i + "-" + pos.Y);
                            break;
                        }
                    case Propulsion.PositionOnCell.UP:
                        {
                            keys.Add(pos.X + "-" + (pos.Y + i));
                            break;
                        }
                    case Propulsion.PositionOnCell.RIGHT:
                        {
                            keys.Add(pos.X - i + "-" + pos.Y);
                            break;
                        }
                    case Propulsion.PositionOnCell.DOWN:
                        {
                            keys.Add(pos.X + "-" + (pos.Y - i));
                            break;
                        }
                    default:
                        {
                            keys.Add(GenerateFoodPositionKey(pos));
                            return keys;
                        }
                }
            }
            return keys;
        }

        /// <summary>
        /// How long food lasts, in seconds at normal speed
        /// </summary>
        public static int FoodExpiryTime
        {
            get
            {
                return s_foodExpiryTime;
            }
            set
            {
                s_foodExpiryTime = value;
            }
        }

        /// <summary>
        /// How long food lasts, in steps, so that it is the same at any speed
        /// </summary>
        public static int FoodExpirySteps
        {
            get
            {
                return s_foodExpiryTime * STEPS_PER_SECOND;
            }
        }

        /// <summary>
        /// 
        /// </summary>
        /// <returns></returns>
        public float Use()
        {
            return m_amount;
        }
    }
}