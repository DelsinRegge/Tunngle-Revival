using System.Windows.Media.Animation;
namespace Revival;
public partial class LaunchWindow:Window {
    internal LaunchWindow(){
        InitializeComponent();
        for(int i=0;i<17;i++){
            double x=354+i*18;
            var line=new System.Windows.Shapes.Line{X1=x,Y1=0,X2=x-310,Y2=310,StrokeThickness=10};
            var brush=new LinearGradientBrush{StartPoint=new(1,0),EndPoint=new(0.3,0.7)};
            brush.GradientStops.Add(new(Color.FromArgb((byte)(12+i*3),210,19,16),0));
            brush.GradientStops.Add(new(Color.FromArgb(0,169,11,12),1));
            line.Stroke=brush;Stripes.Children.Add(line);
        }
        KeyDown+=(_,e)=>{if(e.Key==Key.Escape)Close();};
        if(SystemParameters.ClientAreaAnimation){
            Spinner.BeginAnimation(RotateTransform.AngleProperty,new DoubleAnimation(0,360,TimeSpan.FromSeconds(1)){RepeatBehavior=RepeatBehavior.Forever});
            Shimmer.BeginAnimation(TranslateTransform.XProperty,new DoubleAnimation(-198,487,TimeSpan.FromSeconds(1.65)){RepeatBehavior=RepeatBehavior.Forever});
        }else Shimmer.X=75;
    }
    void CancelLaunch(object sender,RoutedEventArgs e)=>Close();
    void MoveWindow(object sender,MouseButtonEventArgs e){
        if(e.ButtonState==MouseButtonState.Pressed && !e.Handled)DragMove();
    }
}
