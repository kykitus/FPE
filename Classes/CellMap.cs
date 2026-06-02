using Godot;
using IntoTheZone.Classes.RoomCells;
using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Diagnostics.Metrics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks.Dataflow;
using System.Xml;
using static System.Net.Mime.MediaTypeNames;


enum DIRS 
{ UP, RIGHT, DOWN, LEFT }

[GlobalClass]
public partial class CellMap : Resource
{
    Vector3I makeVec3(Vector2I pos) { return new Vector3I(pos.X, pos.Y, 0); }

    //Vector2I[] const_directions = { new Vector2I(0, 1), new Vector2I(0, -1), new Vector2I(1, 0), new Vector2I(-1, 0) }; // Attempt of change will result in an unwanted testicle torsion session
    Vector2I[] const_directions = { new Vector2I(-1, 0), new Vector2I(0, 1), new Vector2I(1, 0),  new Vector2I(0, -1) };
    Vector2I[] const_diagonals = { new Vector2I(-1, 1), new Vector2I(1, 1), new Vector2I(1, -1), new Vector2I(-1, -1) };
    Vector2I[] const_freedom = 
    {
        new Vector2I(-1, 0), new Vector2I(-1, 1),
        new Vector2I(0, 1), new Vector2I(1, 1),
        new Vector2I(1, 0), new Vector2I(1, -1),
        new Vector2I(0, -1), new Vector2I(-1, -1)
    };
    Vector2I[] const_door_points =
    {
        /*new Vector2I(0, -1),*/ new Vector2I(1, -1), new Vector2I(2, -1), /*new Vector2I(3, -1),*/
        /*new Vector2I(-1, 0), new Vector2I(4, 0),*/
        new Vector2I(-1, 1), new Vector2I(4, 1),
        /*new Vector2I(-1, 2), new Vector2I(4, 2),*/
        /*new Vector2I(0, 3),*/ new Vector2I(1, 3), new Vector2I(2, 3), /*new Vector2I(3, 3)*/
    };
    Vector2I[] const_wall_edges = 
    {
        new Vector2I(4, 4), new Vector2I(4, 5), new Vector2I(5,5), new Vector2I(5,4)
    };


    int[] cons_face_directions = { 0, 16, 10, 22 };

    enum WALLS 
    {
        Wall = 5,
        Corner = 6,
        Triplet = 7,
        Fourtet = 8,
        Column = 9,

        BigDoor = 1,
        Door = 2
    };

    private Dictionary<int, Dictionary<int, MapCell>> Map = new Dictionary<int, Dictionary<int, MapCell>>();
    private CellMapGenData MapData = new CellMapGenData();

    GridMap WallMap;

    Godot.Collections.Array<Godot.Collections.Array<Vector2I>> pather = new Godot.Collections.Array<Godot.Collections.Array<Vector2I>>();
    Dictionary<Vector2I, int> temp_map = new Dictionary<Vector2I, int>();
    Dictionary<Vector2I, int> temp_wall_map = new Dictionary<Vector2I, int>();
    int which_path = 0;

    // TEMP MAP REF:
    // 1 = HALLWAY
    // 2 = ROOM
    // 3 = HALLWAY DOOR
    // 4 = ROOM DOOR
    // 5 = SECTION DOORS


    AStarGrid2D PathConnector = new AStarGrid2D();
    Godot.Collections.Array<Vector2I> Rooms_to_connect = new Godot.Collections.Array<Vector2I>();
    Godot.Collections.Array<int> room_counters = new Godot.Collections.Array<int>();


    CellMap() 
    {
        PathConnector.Region = new Rect2I(-1000, -1000, 2000, 2000);
        PathConnector.Update();
        //PathConnector.FillWeightScaleRegion(new Rect2I(-1000, -1000, 2000, 2000), 2f);
        PathConnector.DiagonalMode = AStarGrid2D.DiagonalModeEnum.Never;
        PathConnector.DefaultEstimateHeuristic = AStarGrid2D.Heuristic.Manhattan;
        PathConnector.Update();
    }



    
    public T get_<T>(int x, int y) where T : MapCell { return (T)Map[x][y]; }
    public void set_(int x, int y, MapCell val)
    {
        if (!Map.ContainsKey(x))
        { Map[x] = new Dictionary<int, MapCell>(); }
        if (Map[x].ContainsKey(y)) { GD.Print("nadpisanie"); }
        Map[x][y] = val;
    }
    public T try_get_<T>(int x, int y) where T : MapCell 
    { if (Map.ContainsKey(x)) { if (Map[x].ContainsKey(y)) { return (T)Map[x][y]; } } return null; }
    bool exists(Vector2I pos) { if (Map.ContainsKey(pos.X)) { if (Map[pos.X].ContainsKey(pos.Y)) { return true; } } return false; }

    public bool collides_with_line(Vector2I pos, int direction, int length, bool exclude_first = true) 
    {
        if (exclude_first) { pos += const_directions[direction]; }
        for (int i = 0; i < length; i++)
        {
            if (Map.ContainsKey(pos.X)) { if (Map[pos.X].ContainsKey(pos.Y)) { return true; } }
            pos += const_directions[direction];
        }
        return false;
    }
    public int shoot_collider(Vector2I pos, int direction, int max_length, bool exclude_first = true) 
    {
        if (exclude_first) { pos += const_directions[direction]; }
        for (int i = 0; i < max_length; i++)
        {
            if (Map.ContainsKey(pos.X)) { if (Map[pos.X].ContainsKey(pos.Y)) { return i; } }
            pos += const_directions[direction];
        }
        return max_length+1;
    }
    bool is_closed(Vector2I pos)
    {
        Vector2I ppos = pos;
        for (int i = 0; i < 4; i++)
        {
            ppos = pos + const_directions[i];
            if (!Map.ContainsKey(ppos.X))
            {
                return false;
            }
            else
            {
                if (!Map[ppos.X].ContainsKey(ppos.Y))
                {
                    return false;
                }
            }
        }
        return true;
    }

    Vector2I move_pos(Vector2I pos, int direction, int length) 
    { return pos += const_directions[direction] * length; }

    public Godot.Collections.Array<Vector2I> get_poses(int which) 
    {
        return pather[which];
    }
    public int get_poses_size() { return pather.Count; }

    public void set_WallMap(GridMap wm) { WallMap = wm; }


    public void setup() 
    {
        pather.Add(new Godot.Collections.Array<Vector2I>());// Section
        pather.Add(new Godot.Collections.Array<Vector2I>());// Points
        pather.Add(new Godot.Collections.Array<Vector2I>());// Rooms
        pather.Add(new Godot.Collections.Array<Vector2I>());// Hallways
        pather.Add(new Godot.Collections.Array<Vector2I>());// Clean Hallways
    }

    public void emplace_sections(Godot.Collections.Array<Vector2I> points)
    {
        foreach (var point in points)
        {
            pather[0].Add(point);
        }
    }

    public void emplace_points(Godot.Collections.Array<Vector2I> points)
    { 
        foreach (var point in points)
        {
            grow_point(point);
        }
    }

    public void emplace_rooms(Godot.Collections.Array<Vector2I> points) 
    {
        foreach (var point in points)
        {
            grow_room(point);
        }
    }


    public void connect_rooms() 
    {
        int counter = 0;
        Godot.Collections.Array<int> connected = new Godot.Collections.Array<int>();
        //for (int i = 0; i < Rooms_to_connect.Count; i++)
        foreach (var p in Rooms_to_connect)
        {
            counter = 0;
            foreach (var p2 in Rooms_to_connect)
            {
                if ((p != p2 && counter > 0))
                {
                    counter = 0;
                    var path = PathConnector.GetIdPath(p, p2, false);
                    foreach (var road in path)
                    {
                        pather[3].Add(road);
                        temp_map[road] = 1;
                        PathConnector.FillWeightScaleRegion(new Rect2I(road.X - 2, road.Y - 2, 5, 5), 5f);
                    }
                    foreach (var road in path)
                    {
                        PathConnector.FillWeightScaleRegion(new Rect2I(road.X - 1, road.Y - 1, 3, 3), 5f);
                    }
                    foreach (var road in path) 
                    {
                        PathConnector.SetPointWeightScale(road, 0.1f);
                    }
                    temp_map[p] = 3;
                    temp_map[p2] = 3;
                }
                else
                { 
                    counter++;
                }
                PathConnector.Update();
            }
        }
        fill_Walls();
        temp_map.Clear();
        Rooms_to_connect.Clear();
    }

    void fill_Walls() 
    {
        Random rnd = new Random();
        Vector2I start = Rooms_to_connect[rnd.Next(Rooms_to_connect.Count)];

        flood_fill(start, false);
        /*for (int i = 0; i < 4; i++) 
        { 
            if (temp_map.ContainsKey(start + const_directions[i])) { /*clone_run(start, i, 3); }
        }*/
    }

    void flood_fill(Vector2I pos, bool big_room)
    {
        
        if (!temp_map.ContainsKey(pos)) { return; }
        if (temp_map[pos] == 2 || temp_map[pos] == 0) { return; }
        if (temp_map[pos] != 3) 
        {
            int dcount = 0;

            for (int i = 0; i < 4; i++) { if (temp_map.ContainsKey(pos + const_diagonals[i])) { dcount++; } }


            temp_map[pos] = 2;
            if (dcount > 3) { temp_map[pos] = 0; return; }
        }
        
        pather[4].Add(pos);



        // ANCHORS

        int neightbours = 0;


        foreach (Vector2 i in const_directions) {  }




        //
        


        Vector2I next_pos = new Vector2I();
        for (int i = 0; i < 4; i++) 
        {
            next_pos = pos + const_directions[i];
            if (exists(next_pos)) 
            {
                switch (compare_rooms(temp_map[pos], temp_map[next_pos])) 
                {
                    case 2:

                        break;
                    case 3:
                        break;
                    case 5:
                        break;
                }
            }
            flood_fill(next_pos, false);
        }
    }

    public int compare_rooms(int a, int b) //returns wall template signal 
    {
        switch (a)
        {
            case 1:
                if (b == 2) { return 2; }
                break;
            case 2:
                if (b == 1) { return 2; }
                break;
            case 3:
                if (b == 4) { return 3; }
                break;
            case 4:
                if (b == 3) { return 3; }
                break;
            case 5:
                if (b == 5) { return 5; }
                break;
        }
        return 0;
    }

    // WALL TEMPLATES
    // 0 = NONE
    // 1 = INVASIVE WALL
    // 2 = GENTLE WALL
    // 3 = INVASIVE DOOR
    // 4 = GENTLE DOOR
    // 5 = BIG DOOR

    //  INVASIVE = PLACES ALL 4 Chunks    |||  GENTLE = IGNORES EDGE WALLS IF ARE ALREADY TAKEN

    public void gwall(Vector2I pos, int dir) 
    {
        dir += 4;
        Vector2I next_pos = pos * const_wall_edges[dir];
        dir = (dir - 1) % 4;

        if (!temp_wall_map.ContainsKey(next_pos)) 
        { WallMap.SetCellItem(makeVec3(next_pos), (int)WALLS.Wall, dir); }

        WallMap.SetCellItem(makeVec3(next_pos + const_directions[dir]), (int)WALLS.Wall, dir);
        WallMap.SetCellItem(makeVec3(next_pos + const_directions[dir] * 2), (int)WALLS.Wall, dir);

        if (!temp_wall_map.ContainsKey(next_pos + const_directions[dir] * 3)) 
        { WallMap.SetCellItem(makeVec3(next_pos + const_directions[dir] * 3), (int)WALLS.Wall, dir); }
    }

    public void grow_point(Vector2I pos)
    {
        /*
        pather[1].Add(pos);
        pather[1].Add(new Vector2I(pos.X, pos.Y + 1));
        pather[1].Add(new Vector2I(pos.X + 1, pos.Y + 1));
        pather[1].Add(new Vector2I(pos.X + 1, pos.Y));

        PathConnector.SetPointSolid(pos);
        PathConnector.SetPointSolid(new Vector2I(pos.X, pos.Y + 1));
        PathConnector.SetPointSolid(new Vector2I(pos.X + 1, pos.Y + 1));
        PathConnector.SetPointSolid(new Vector2I(pos.X + 1, pos.Y));
        */
        for (int i = pos.X-1; i <= pos.X+1; i++)
        {
            for (int j = pos.Y-1; j <= pos.Y+1; j++)
            {
                PathConnector.SetPointSolid(new Vector2I(i, j));
                pather[1].Add(new Vector2I(i, j));
            }
        }
    }

    public void grow_room(Vector2I pos, int dir = 0)
    {
        Random rnd = new Random();
        Vector2I rotation_lengths = new Vector2I(0, 0);
        if (rnd.Next(2) == 0) { rotation_lengths.X = 3; rotation_lengths.Y = 4; }
        else { rotation_lengths.X = 4; rotation_lengths.Y = 3; }

            pos -= new Vector2I(2, 1);
        for (int i = pos.X; i <= pos.X + rotation_lengths.X; i++)
        {
            for (int j = pos.Y; j <= pos.Y + rotation_lengths.Y; j++)
            {
                PathConnector.SetPointSolid(new Vector2I(i, j));
                pather[2].Add(new Vector2I(i, j));
            }
        }
        PathConnector.FillWeightScaleRegion(new Rect2I(pos.X-1, pos.Y-1, rotation_lengths.X+2, rotation_lengths.Y+2),4f);
        PathConnector.FillWeightScaleRegion(new Rect2I(pos.X-2, pos.Y-2, rotation_lengths.X+4, rotation_lengths.Y+4),1f);

        Vector2I temp_pos = pos;
        int place = 0;

        while (true) 
        {
            place = rnd.Next(6);
            temp_pos = pos + const_door_points[place];
            if (!PathConnector.IsPointSolid(temp_pos))
            { Rooms_to_connect.Add(temp_pos); room_counters.Add(2); break; }
        }
    }

    //
}





public class DirectionAgent 
{
    int Dir = (int)DIRS.UP;
    int Taboo_Dir = (int)DIRS.DOWN;
    int[] const_directions = [44, 28, 0, 28];
    int[] directions = [44, 28, 0, 28];
    public int draw_direction() 
    {
        Random rnd = new Random();
        int draw = rnd.Next(1, 101);

        for (int i = 0; i < 4; i++) 
        {
            draw -= directions[i];
            if (draw < 0) { return i; }
        }
        return 0;
    }
    public void set_all(int maindir, Vector3I values) 
    {
        directions = new int[4];
        directions[(maindir - 1)%4] = values.X;
        directions[maindir%4] = values.Y;
        directions[(maindir + 1)%4] = values.Z;
    }
    public void rotate_to(int to) 
    {
        /*for (int i = 0; i < 4; i++) 
        {
        {
            directions[i] = const_directions[to];
            to = (to+1) % 4;
        }*/
        Dir = to;
        Taboo_Dir = (to + 2) % 4;

        to += 4;
        directions[0] = const_directions[to % 4];
        directions[1] = const_directions[(to - 1) % 4];
        directions[2] = const_directions[(to + 2) % 4];
        directions[3] = const_directions[(to + 1) % 4];

    }
    public DirectionAgent(int dir) { rotate_to(dir); }
}

public class CellMapGenData 
{

    // PARAMETERS

    public List<SectionData> Sections = new List<SectionData>();
    public int MainRoomSize = 30;


    // TEMP


    // MISC
    Random rnd = new Random();
    public int random(int min, int max) { return rnd.Next(min, max); } // Too lazy to create random every time


    public CellMapGenData() {}
}

public class SectionData 
{
    public string Name = "Section";
    public int Rooms = 5;
    public int ItemId = 0;
    public Vector2I CenterPosition;

    public SectionData(string name, int rooms, int itemId, Vector2I centerPosition)
    {
        Name = name;
        Rooms = rooms;
        ItemId = itemId;
        CenterPosition = centerPosition;
    }
}

public class DrawableShape 
{
    public static void Room_draw_on(ref CellMap src, Vector2I from, int dir_to) 
    {
        Random rnd = new Random();
        int decided_dir = ((dir_to % 2) == 0) ? dir_to : rnd.Next(dir_to-1, dir_to+2);
        bool can_place_by_longer = (src.shoot_collider(from, decided_dir, 4) == 4) ? true : false;
        
    }
    public static bool Room_fits_on(ref CellMap src, Vector2I from, int dir_to) 
    {

        return true;
    }


    static void draw_room_rectangle(ref CellMap src, Vector2I from, Vector2I dimensions, MapCell type)
    {
        Vector2I sign = new Vector2I(Math.Sign(dimensions.X), Math.Sign(dimensions.Y));
        Vector2I dest = dimensions + from;

        src.set_(from.X, from.Y, type);
        src.set_(dest.X, from.Y, type);
        src.set_(from.X, dest.Y, type);
        src.set_(dest.X, dest.Y, type);

    }

    static void draw_fillament_rectangle(ref CellMap src, Vector2I from, Vector2I dimensions) 
    {
        Vector2I sign = new Vector2I(Math.Sign(dimensions.X), Math.Sign(dimensions.Y));
        Vector2I dest = dimensions + from;

        for (int i = from.X; i != dest.X; i += sign.X)
        {
            for (int j = from.Y; j != dest.Y; j += sign.Y) 
            {
                src.set_(i, j, new FillCell());
            }
        }
    }
}

public class MapCell {}
public class FillCell : MapCell {}






public class FrameAnchor 
{
    public Vector2 position = Vector2.Zero;
    public Vector2 direction_align;



    public Vector2 fetch_corner(Vector2 pos, int preference) 
    {


        return Vector2.Zero;
    }
}