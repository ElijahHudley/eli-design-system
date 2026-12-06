using StudioEli;
using Button = StudioEli.Button;

namespace design_system.Gallery;

public partial class GalleryPage
{
    const string ReplyText =
        "The north room has the softer light before ten, so I would start the portraits there and move to the street " +
        "set once the sun clears the roofline. I will bring the 50mm and the 85mm, plus a reflector for the doorway. " +
        "Film scans follow two days after the digital proofs.";

    IEnumerable<View> ConversationSections()
    {
        var scroller = new MessageScroller { HeightRequest = 460 };
        CancellationTokenSource? streaming = null;
        scroller.Unloaded += (_, _) => streaming?.Cancel();

        var trace = new Trace();
        trace.Steps.Add(new TraceStep { Label = "Read booking S-014", State = TraceState.Done, Meta = "0.2 S" });
        trace.Steps.Add(new TraceStep
        {
            Label = "Check studio calendar",
            State = TraceState.Done,
            Meta = "1.1 S",
            Detail = "GET /calendar?room=north&date=2026-12-14\n200 OK · 3 slots free",
        });
        trace.Steps.Add(new TraceStep { Label = "Hold 09:00 slot", State = TraceState.Failed, Meta = "TIMEOUT" });
        trace.Steps.Add(new TraceStep { Label = "Draft reply", State = TraceState.Pending });

        var group = new MessageGroup();
        group.Messages.Add(new Message { Sender = "Mara Quist", Time = "09:12", Initials = "MQ", Child = new Bubble { Text = "Morning. Is the north room free on the 14th?" } });
        group.Messages.Add(new Message
        {
            Initials = "MQ",
            Child = new Bubble
            {
                Text = "We would like portraits and a few street frames.",
                Reactions = [new Reaction("+1", 2, IsMine: true), new Reaction("Film", 1)],
            },
        });

        var files = new VerticalStackLayout
        {
            Spacing = Tokens.Space.S8,
            Children =
            {
                new Attachment { FileName = "booking-terms-2026-final-signed.pdf", SizeBytes = 248_000 },
                new Attachment { FileName = "moodboard_north_room_v3_with_notes.key", SizeBytes = 18_400_000, Progress = .42 },
                new Attachment { FileName = "contact-sheet.tiff", SizeBytes = 96_000_000, Error = "Too large" },
                new Attachment { FileName = "door.jpg", SizeBytes = 2_100_000, Variant = AttachmentVariant.Tile, TypeCode = "JPG" },
            },
        };

        scroller.Items.Add(new Marker { Kind = MarkerKind.Separator, Text = "Yesterday" });
        scroller.Items.Add(group);
        scroller.Items.Add(new Message { Sender = "Eli", Time = "09:20", Initials = "EL", Align = MessageAlign.End, Status = "Read", Child = new Bubble { Text = "It is. Sending the terms now." } });
        scroller.Items.Add(new Marker { Kind = MarkerKind.Note, Text = "Booking S-014 moved to Dec 14" });
        scroller.Items.Add(new Marker { Kind = MarkerKind.Separator, Text = "Today" });
        scroller.Items.Add(new Message { Sender = "Eli", Time = "10:02", Initials = "EL", Align = MessageAlign.End, Status = "Failed", IsFailed = true, Child = new Bubble { Child = files } });
        scroller.Items.Add(new Message { Sender = "Studio assistant", Time = "10:03", Initials = "SA", Child = new Bubble { Child = trace } });

        int incoming = 0;
        var add = new Button { Text = "Add message", Size = ButtonSize.Sm };
        add.Clicked += (_, _) => scroller.Items.Add(new Message
        {
            Sender = "Mara Quist",
            Time = DateTime.Now.ToString("HH:mm"),
            Initials = "MQ",
            Child = new Bubble { Text = $"Follow-up {++incoming}: can we add a second look?" },
        });

        var stream = new Button { Text = "Stream reply", Size = ButtonSize.Sm, Variant = ButtonVariant.Primary };
        stream.Clicked += async (_, _) =>
        {
            streaming?.Cancel();
            streaming = new CancellationTokenSource();
            var ct = streaming.Token;
            var status = new Marker { Kind = MarkerKind.Status, Text = "Writing" };
            var bubble = new Bubble { Text = "" };
            var reply = new Message { Sender = "Studio assistant", Time = DateTime.Now.ToString("HH:mm"), Initials = "SA", Child = bubble };
            scroller.Items.Add(status);
            scroller.Items.Add(reply);
            stream.IsBusy = true;
            try
            {
                foreach (var word in ReplyText.Split(' '))
                {
                    await Task.Delay(70, ct);
                    bubble.Text = string.IsNullOrEmpty(bubble.Text) ? word : $"{bubble.Text} {word}";
                }
                status.IsRunning = false;
                status.Text = "Done";
                reply.Actions.Add(new IconButton(SymbolKind.Check, "Accept") { Size = 28 });
                reply.Actions.Add(new IconButton(IconKind.Refresh, "Regenerate") { Size = 28 });
            }
            catch (OperationCanceledException)
            {
                status.IsRunning = false;
                status.Text = "Stopped";
            }
            finally
            {
                stream.IsBusy = false;
            }
        };

        var advance = new Button { Text = "Advance trace", Size = ButtonSize.Sm };
        advance.Clicked += (_, _) =>
        {
            var running = trace.Steps.FirstOrDefault(s => s.State == TraceState.Running);
            if (running is not null)
            {
                running.State = TraceState.Done;
                running.Meta = "0.8 S";
                return;
            }
            var failed = trace.Steps.FirstOrDefault(s => s.State == TraceState.Failed);
            if (failed is not null)
            {
                failed.State = TraceState.Running;
                failed.Meta = null;
                return;
            }
            if (trace.Steps.FirstOrDefault(s => s.State == TraceState.Pending) is { } next) next.State = TraceState.Running;
        };

        var composer = new MessageComposer { Placeholder = "Message Mara", MaxLength = 500 };
        int uploads = 0;
        composer.AttachCommand = new Command(async () =>
        {
            var file = new Attachment { FileName = $"proof-{++uploads:00}.jpg", SizeBytes = 3_400_000, Progress = 0, CanRemove = true };
            file.RemoveClicked += (_, _) => composer.Attachments.Remove(file);
            composer.Attachments.Add(file);
            for (var p = .1; p <= 1.0001 && composer.Attachments.Contains(file) && composer.Handler is not null; p += .1)
            {
                await Task.Delay(120);
                file.Progress = p;
            }
            file.Progress = null;
        });
        composer.Sent += (_, text) =>
        {
            View content = new Bubble { Text = text };
            if (composer.Attachments.Count > 0)
            {
                var list = new VerticalStackLayout { Spacing = Tokens.Space.S8 };
                if (!string.IsNullOrEmpty(text)) list.Add(new TextBlock(Tokens.Text.Body, Tokens.Key.Ink, text).Wrapping());
                foreach (var a in composer.Attachments.OfType<Attachment>())
                    list.Add(new Attachment { FileName = a.FileName, SizeBytes = a.SizeBytes });
                content = new Bubble { Child = list };
                composer.Attachments.Clear();
            }
            scroller.Items.Add(new Message { Sender = "Eli", Time = DateTime.Now.ToString("HH:mm"), Initials = "EL", Align = MessageAlign.End, Status = "Sent", Child = content });
            _ = scroller.ScrollToEndAsync(animated: !Motion.Reduced);
        };

        yield return Section("Message scroller", Narrow(new VerticalStackLayout
        {
            Spacing = Tokens.Space.S12,
            Children =
            {
                new Panel { StrokeInk = Tokens.Key.Rule, Padding = new Thickness(Tokens.Space.S16, 0), Content = scroller },
                composer,
                Row(add, stream, advance),
            },
        }, 640));

        yield return Section("Marker",
            Narrow(new Marker { Kind = MarkerKind.Status, Text = "Uploading 2 files" }, 480),
            Narrow(new Marker { Kind = MarkerKind.Note, Text = "Mara joined the thread" }, 480),
            Narrow(new Marker { Kind = MarkerKind.Separator, Text = "Today" }, 480));

        var rows = new VerticalStackLayout
        {
            Children =
            {
                new ThreadRow { Title = "Mara Quist", Preview = "We would like portraits and a few street frames.", Time = "09:12", Count = 3, Initials = "MQ" },
                new ThreadRow { Title = "Booking S-014", Preview = "Terms signed", Time = "MON", Initials = "S", IsSelected = true },
                new ThreadRow { Title = "Jon Ferreira", Preview = "Thanks, the prints arrived in perfect shape.", Time = "DEC 02", Initials = "JF" },
            },
        };
        foreach (var row in rows.Children.OfType<ThreadRow>())
        {
            var r = row;
            r.Clicked += (_, _) =>
            {
                foreach (var other in rows.Children.OfType<ThreadRow>()) other.IsSelected = other == r;
                r.Count = 0;
            };
        }
        yield return Section("Thread row", Narrow(rows, 480));
    }
}
