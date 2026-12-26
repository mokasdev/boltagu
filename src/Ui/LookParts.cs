namespace Boltagu.Ui
{
    /// 부품의 모양. .xaml 파일로 두면 net48 빌드가 System.Web 참조를 따로 요구해서 실행할 때 읽는다.
    internal static class LookParts
    {
        public const string Xaml = """
            <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation"
                                xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">

                <SolidColorBrush x:Key="Paper" Color="#FFF8EC" />
                <SolidColorBrush x:Key="Raised" Color="#FFFDF9" />
                <SolidColorBrush x:Key="Line" Color="#EADBC4" />
                <SolidColorBrush x:Key="Hover" Color="#FCEFDB" />
                <SolidColorBrush x:Key="Tint" Color="#F9E2C5" />
                <SolidColorBrush x:Key="Press" Color="#F5D8B6" />
                <SolidColorBrush x:Key="Ink" Color="#4A3324" />
                <SolidColorBrush x:Key="SoftInk" Color="#7A5943" />
                <SolidColorBrush x:Key="Off" Color="#9C8069" />
                <SolidColorBrush x:Key="Accent" Color="#B85420" />
                <SolidColorBrush x:Key="AccentDeep" Color="#994214" />
                <SolidColorBrush x:Key="AccentPress" Color="#7E3510" />

                <Style x:Key="FocusRing">
                    <Setter Property="Control.Template">
                        <Setter.Value>
                            <ControlTemplate>
                                <Rectangle Margin="-2" RadiusX="11" RadiusY="11" Stroke="{StaticResource Accent}" StrokeThickness="2" />
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style x:Key="Flat" TargetType="Button">
                    <Setter Property="Foreground" Value="{StaticResource SoftInk}" />
                    <Setter Property="Background" Value="Transparent" />
                    <Setter Property="Padding" Value="10,5" />
                    <Setter Property="HorizontalContentAlignment" Value="Center" />
                    <Setter Property="FocusVisualStyle" Value="{StaticResource FocusRing}" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="Button">
                                <Border x:Name="Back" Background="{TemplateBinding Background}" CornerRadius="9" Padding="{TemplateBinding Padding}">
                                    <ContentPresenter HorizontalAlignment="{TemplateBinding HorizontalContentAlignment}" VerticalAlignment="Center" />
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property="IsMouseOver" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource Hover}" />
                                        <Setter Property="Foreground" Value="{StaticResource Ink}" />
                                    </Trigger>
                                    <Trigger Property="IsPressed" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource Press}" />
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style x:Key="MenuRow" TargetType="Button" BasedOn="{StaticResource Flat}">
                    <Setter Property="Foreground" Value="{StaticResource Ink}" />
                    <Setter Property="HorizontalContentAlignment" Value="Left" />
                    <Setter Property="Padding" Value="14,8" />
                </Style>

                <Style x:Key="Main" TargetType="Button">
                    <Setter Property="Foreground" Value="White" />
                    <Setter Property="Background" Value="{StaticResource Accent}" />
                    <Setter Property="Padding" Value="18,7" />
                    <Setter Property="FocusVisualStyle" Value="{StaticResource FocusRing}" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="Button">
                                <Border x:Name="Back" Background="{TemplateBinding Background}" CornerRadius="11" Padding="{TemplateBinding Padding}">
                                    <ContentPresenter HorizontalAlignment="Center" VerticalAlignment="Center" />
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property="IsMouseOver" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource AccentDeep}" />
                                    </Trigger>
                                    <Trigger Property="IsPressed" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource AccentPress}" />
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style x:Key="PouchRow" TargetType="ListBoxItem">
                    <Setter Property="Foreground" Value="{StaticResource Ink}" />
                    <Setter Property="HorizontalContentAlignment" Value="Stretch" />
                    <Setter Property="Padding" Value="8" />
                    <Setter Property="Margin" Value="0,1" />
                    <Setter Property="FocusVisualStyle" Value="{x:Null}" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="ListBoxItem">
                                <Border x:Name="Back" Background="Transparent" BorderBrush="Transparent" BorderThickness="1.5" CornerRadius="12" Padding="{TemplateBinding Padding}">
                                    <ContentPresenter />
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property="IsMouseOver" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource Hover}" />
                                    </Trigger>
                                    <Trigger Property="IsSelected" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource Tint}" />
                                    </Trigger>
                                    <Trigger Property="Tag" Value="held">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource Press}" />
                                    </Trigger>
                                    <Trigger Property="IsKeyboardFocused" Value="True">
                                        <Setter TargetName="Back" Property="BorderBrush" Value="{StaticResource Accent}" />
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style TargetType="ListBox">
                    <Setter Property="Background" Value="Transparent" />
                    <Setter Property="ScrollViewer.HorizontalScrollBarVisibility" Value="Disabled" />
                    <Setter Property="ScrollViewer.VerticalScrollBarVisibility" Value="Auto" />
                    <Setter Property="ScrollViewer.CanContentScroll" Value="False" />
                    <Setter Property="FocusVisualStyle" Value="{x:Null}" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="ListBox">
                                <ScrollViewer Focusable="False">
                                    <ItemsPresenter />
                                </ScrollViewer>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style x:Key="Blank" TargetType="RepeatButton">
                    <Setter Property="Focusable" Value="False" />
                    <Setter Property="IsTabStop" Value="False" />
                    <Setter Property="Background" Value="Transparent" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="RepeatButton">
                                <Border Background="Transparent">
                                    <Border Height="4" CornerRadius="2" Background="{TemplateBinding Background}" />
                                </Border>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style TargetType="ScrollBar">
                    <Setter Property="Width" Value="10" />
                    <Setter Property="MinWidth" Value="10" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="ScrollBar">
                                <Track x:Name="PART_Track" IsDirectionReversed="True">
                                    <Track.DecreaseRepeatButton>
                                        <RepeatButton Command="ScrollBar.PageUpCommand" Style="{StaticResource Blank}" />
                                    </Track.DecreaseRepeatButton>
                                    <Track.IncreaseRepeatButton>
                                        <RepeatButton Command="ScrollBar.PageDownCommand" Style="{StaticResource Blank}" />
                                    </Track.IncreaseRepeatButton>
                                    <Track.Thumb>
                                        <Thumb MinHeight="28">
                                            <Thumb.Template>
                                                <ControlTemplate TargetType="Thumb">
                                                    <Border Background="Transparent">
                                                        <Border x:Name="Grip" Width="5" CornerRadius="2.5" HorizontalAlignment="Right" Background="{StaticResource Off}" Opacity="0.65" />
                                                    </Border>
                                                    <ControlTemplate.Triggers>
                                                        <Trigger Property="IsMouseOver" Value="True">
                                                            <Setter TargetName="Grip" Property="Opacity" Value="1" />
                                                        </Trigger>
                                                    </ControlTemplate.Triggers>
                                                </ControlTemplate>
                                            </Thumb.Template>
                                        </Thumb>
                                    </Track.Thumb>
                                </Track>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style TargetType="Slider">
                    <Setter Property="Height" Value="28" />
                    <Setter Property="IsMoveToPointEnabled" Value="True" />
                    <Setter Property="FocusVisualStyle" Value="{StaticResource FocusRing}" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="Slider">
                                <Grid Background="Transparent">
                                    <Border Height="4" Margin="2,0" CornerRadius="2" Background="{StaticResource Line}" />
                                    <Track x:Name="PART_Track">
                                        <Track.DecreaseRepeatButton>
                                            <RepeatButton Command="Slider.DecreaseLarge" Style="{StaticResource Blank}" Background="{StaticResource Accent}" />
                                        </Track.DecreaseRepeatButton>
                                        <Track.IncreaseRepeatButton>
                                            <RepeatButton Command="Slider.IncreaseLarge" Style="{StaticResource Blank}" />
                                        </Track.IncreaseRepeatButton>
                                        <Track.Thumb>
                                            <Thumb Focusable="False">
                                                <Thumb.Template>
                                                    <ControlTemplate TargetType="Thumb">
                                                        <Ellipse x:Name="Grip" Width="20" Height="20" Fill="{StaticResource Raised}" Stroke="{StaticResource Accent}" StrokeThickness="4" />
                                                        <ControlTemplate.Triggers>
                                                            <Trigger Property="IsMouseOver" Value="True">
                                                                <Setter TargetName="Grip" Property="Fill" Value="{StaticResource Tint}" />
                                                            </Trigger>
                                                            <Trigger Property="IsDragging" Value="True">
                                                                <Setter TargetName="Grip" Property="Fill" Value="{StaticResource Accent}" />
                                                            </Trigger>
                                                        </ControlTemplate.Triggers>
                                                    </ControlTemplate>
                                                </Thumb.Template>
                                            </Thumb>
                                        </Track.Thumb>
                                    </Track>
                                </Grid>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style x:Key="Switch" TargetType="CheckBox">
                    <Setter Property="Foreground" Value="{StaticResource Ink}" />
                    <Setter Property="HorizontalContentAlignment" Value="Stretch" />
                    <Setter Property="Cursor" Value="Hand" />
                    <Setter Property="FocusVisualStyle" Value="{StaticResource FocusRing}" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="CheckBox">
                                <DockPanel Background="Transparent" LastChildFill="True">
                                    <Border x:Name="Groove" DockPanel.Dock="Right" Width="42" Height="24" CornerRadius="12" Margin="14,0,0,0" VerticalAlignment="Center" Background="{StaticResource Off}">
                                        <Border x:Name="Knob" Width="18" Height="18" Margin="3" CornerRadius="9" Background="White" HorizontalAlignment="Left" />
                                    </Border>
                                    <ContentPresenter VerticalAlignment="Center" />
                                </DockPanel>
                                <ControlTemplate.Triggers>
                                    <Trigger Property="IsChecked" Value="True">
                                        <Setter TargetName="Groove" Property="Background" Value="{StaticResource Accent}" />
                                        <Setter TargetName="Knob" Property="HorizontalAlignment" Value="Right" />
                                    </Trigger>
                                    <Trigger Property="IsMouseOver" Value="True">
                                        <Setter TargetName="Knob" Property="Background" Value="{StaticResource Hover}" />
                                    </Trigger>
                                    <Trigger Property="IsPressed" Value="True">
                                        <Setter TargetName="Knob" Property="Width" Value="23" />
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style x:Key="CoatTile" TargetType="RadioButton">
                    <Setter Property="Foreground" Value="{StaticResource Ink}" />
                    <Setter Property="Cursor" Value="Hand" />
                    <Setter Property="FocusVisualStyle" Value="{StaticResource FocusRing}" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="RadioButton">
                                <Border x:Name="Back" Background="{StaticResource Raised}" BorderBrush="{StaticResource Line}" BorderThickness="2" CornerRadius="14" Padding="4,8,4,7">
                                    <ContentPresenter HorizontalAlignment="Center" />
                                </Border>
                                <ControlTemplate.Triggers>
                                    <Trigger Property="IsMouseOver" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource Hover}" />
                                    </Trigger>
                                    <Trigger Property="IsChecked" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource Tint}" />
                                        <Setter TargetName="Back" Property="BorderBrush" Value="{StaticResource Accent}" />
                                    </Trigger>
                                    <Trigger Property="IsPressed" Value="True">
                                        <Setter TargetName="Back" Property="Background" Value="{StaticResource Press}" />
                                    </Trigger>
                                </ControlTemplate.Triggers>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>

                <Style TargetType="ToolTip">
                    <Setter Property="Foreground" Value="{StaticResource Ink}" />
                    <Setter Property="HasDropShadow" Value="False" />
                    <Setter Property="Template">
                        <Setter.Value>
                            <ControlTemplate TargetType="ToolTip">
                                <Border Background="{StaticResource Raised}" BorderBrush="{StaticResource Line}" BorderThickness="1" CornerRadius="7" Padding="9,5">
                                    <ContentPresenter />
                                </Border>
                            </ControlTemplate>
                        </Setter.Value>
                    </Setter>
                </Style>
            </ResourceDictionary>
            """;
    }
}
