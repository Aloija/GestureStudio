partial class Studio{
 void ComboTheme(){
 var styles=(ResourceDictionary)System.Windows.Markup.XamlReader.Parse("""
 <ResourceDictionary xmlns="http://schemas.microsoft.com/winfx/2006/xaml/presentation" xmlns:x="http://schemas.microsoft.com/winfx/2006/xaml">
 <Style TargetType="ComboBoxItem">
 <Setter Property="Foreground" Value="{DynamicResource SurfaceF1F3F6}"/><Setter Property="Background" Value="Transparent"/><Setter Property="Padding" Value="10,8"/><Setter Property="HorizontalContentAlignment" Value="Stretch"/>
 <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBoxItem">
 <Border x:Name="Row" Background="{TemplateBinding Background}" CornerRadius="5" Margin="2,1" Padding="{TemplateBinding Padding}">
 <DockPanel><Border x:Name="SelectedBar" Width="3" Margin="0,0,7,0" Background="Transparent" CornerRadius="1"/><ContentPresenter VerticalAlignment="Center"/></DockPanel>
 </Border>
 <ControlTemplate.Triggers>
 <Trigger Property="IsHighlighted" Value="True"><Setter TargetName="Row" Property="Background" Value="{DynamicResource Surface45474C}"/></Trigger>
 <Trigger Property="IsSelected" Value="True"><Setter TargetName="Row" Property="Background" Value="{DynamicResource Surface404348}"/><Setter TargetName="SelectedBar" Property="Background" Value="{DynamicResource AccentBrush}"/></Trigger>
 <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".5"/></Trigger>
 </ControlTemplate.Triggers></ControlTemplate></Setter.Value></Setter>
 </Style>
 <Style TargetType="ComboBox">
 <Setter Property="Foreground" Value="{DynamicResource SurfaceF1F3F6}"/><Setter Property="Background" Value="{DynamicResource Surface34363A}"/><Setter Property="BorderBrush" Value="{DynamicResource Surface53565C}"/><Setter Property="BorderThickness" Value="1"/><Setter Property="Padding" Value="9,7"/><Setter Property="MinHeight" Value="33"/><Setter Property="MaxDropDownHeight" Value="340"/>
 <Setter Property="Template"><Setter.Value><ControlTemplate TargetType="ComboBox">
 <Grid>
 <ToggleButton x:Name="Drop" Focusable="False" ClickMode="Press" IsChecked="{Binding IsDropDownOpen,Mode=TwoWay,RelativeSource={RelativeSource TemplatedParent}}" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}">
 <ToggleButton.Template><ControlTemplate TargetType="ToggleButton"><Border x:Name="Box" Background="{TemplateBinding Background}" BorderBrush="{TemplateBinding BorderBrush}" BorderThickness="{TemplateBinding BorderThickness}" CornerRadius="6"><Grid><Path HorizontalAlignment="Right" VerticalAlignment="Center" Margin="0,0,10,0" Data="M 0 0 L 4 4 8 0" Stroke="#D4D8DD" StrokeThickness="1.5" StrokeLineJoin="Round"/></Grid></Border>
 <ControlTemplate.Triggers><Trigger Property="IsMouseOver" Value="True"><Setter TargetName="Box" Property="Background" Value="{DynamicResource Surface414348}"/></Trigger><Trigger Property="IsChecked" Value="True"><Setter TargetName="Box" Property="BorderBrush" Value="{DynamicResource AccentBrush}"/></Trigger></ControlTemplate.Triggers>
 </ControlTemplate></ToggleButton.Template>
 </ToggleButton>
 <ContentPresenter x:Name="Selected" Margin="10,3,28,3" HorizontalAlignment="Left" VerticalAlignment="Center" IsHitTestVisible="False" Content="{TemplateBinding SelectionBoxItem}" ContentTemplate="{TemplateBinding SelectionBoxItemTemplate}" ContentTemplateSelector="{TemplateBinding ItemTemplateSelector}"/>
 <TextBox x:Name="PART_EditableTextBox" Visibility="Collapsed" Margin="5,2,27,2" BorderThickness="0" Padding="5,2" Foreground="{DynamicResource SurfaceF1F3F6}" CaretBrush="#F1F3F6" Background="{DynamicResource Surface34363A}" VerticalContentAlignment="Center"/>
 <Popup x:Name="PART_Popup" Placement="Bottom" PlacementTarget="{Binding RelativeSource={RelativeSource TemplatedParent}}" IsOpen="{TemplateBinding IsDropDownOpen}" AllowsTransparency="True" Focusable="False" PopupAnimation="Fade">
 <Border MinWidth="{Binding ActualWidth, RelativeSource={RelativeSource TemplatedParent}}" MaxHeight="{TemplateBinding MaxDropDownHeight}" Background="{DynamicResource Surface2B2C2F}" BorderBrush="#5B5D63" BorderThickness="1" CornerRadius="7" Padding="3">
 <ScrollViewer VerticalScrollBarVisibility="Auto" HorizontalScrollBarVisibility="Disabled"><ItemsPresenter KeyboardNavigation.DirectionalNavigation="Contained"/></ScrollViewer>
 </Border></Popup>
 </Grid>
 <ControlTemplate.Triggers>
 <Trigger Property="IsEditable" Value="True"><Setter TargetName="Selected" Property="Visibility" Value="Collapsed"/><Setter TargetName="PART_EditableTextBox" Property="Visibility" Value="Visible"/></Trigger>
 <Trigger Property="IsEnabled" Value="False"><Setter Property="Opacity" Value=".5"/></Trigger>
 <Trigger Property="IsKeyboardFocusWithin" Value="True"><Setter TargetName="Drop" Property="BorderBrush" Value="{DynamicResource AccentBrush}"/></Trigger>
 </ControlTemplate.Triggers>
 </ControlTemplate></Setter.Value></Setter>
 </Style></ResourceDictionary>
 """);
 Application.Current.Resources.MergedDictionaries.Add(styles);
 }
}

